/*
 * HỆ THỐNG ĐIỂM DANH RFID - ESP32 + PN532 (SPI) + OLED SSD1306 + Buzzer
 * Báo cáo nhóm 9 - Khoa CNTT, ĐH Nha Trang
 *
 * Luồng: chạm thẻ -> PN532 đọc UID -> POST {uid, deviceId} lên backend ASP.NET Core
 *        -> nhận kết quả -> hiển thị OLED + báo còi.
 *
 * THƯ VIỆN CẦN CÀI (Library Manager):
 *   - Adafruit PN532
 *   - Adafruit SSD1306  (kéo theo Adafruit GFX)
 *   - ArduinoJson
 *
 * CHÂN (theo báo cáo):
 *   PN532 (SPI):  SCK=14, MISO=12, MOSI=13, SS=15   (gạt module PN532 sang chế độ SPI!)
 *   OLED (I2C):   SDA=21, SCL=22
 *   Buzzer:       GPIO17
 *
 * NHẬN DIỆN THIẾT BỊ (Cách A): mỗi board đặt DEVICE_ID riêng (= 1 phòng, khớp MaTB trong
 *   bảng ThietBis). Lúc khởi động màn OLED hiện DEVICE_ID + MAC để biết board nào là phòng
 *   nào; màn chờ cũng luôn hiện DEVICE_ID. Nhớ dán nhãn board cho khớp.
 *
 * Lưu ý: GPIO12 (MISO) là chân strapping - khi khởi động đừng để nó bị kéo lên mức cao.
 *        OLED dùng font mặc định nên hiển thị chữ KHÔNG dấu để tránh lỗi font.
 */

#include <WiFi.h>
#include <HTTPClient.h>
#include <Wire.h>
#include <SPI.h>
#include <Adafruit_PN532.h>
#include <Adafruit_GFX.h>
#include <Adafruit_SSD1306.h>
#include <ArduinoJson.h>

// ===================== CẤU HÌNH (SỬA LẠI) =====================
#include "secrets.h"   // WIFI_SSID, WIFI_PASS: file riêng, không commit (mẫu: secrets.example.h)
const char* BACKEND_URL = "https://your-backend.example.com/api/attendance"; // URL công khai
const char* DEVICE_ID   = "ESP_G3104";         // mã thiết bị = phòng (khớp MaTB trong SQL)
// =============================================================

// ---- Chân PN532 (software SPI) ----
#define PN532_SCK   14
#define PN532_MISO  12
#define PN532_MOSI  13
#define PN532_SS    15
Adafruit_PN532 nfc(PN532_SCK, PN532_MISO, PN532_MOSI, PN532_SS);

// ---- OLED ----
#define I2C_SDA 21
#define I2C_SCL 22
#define OLED_W  128
#define OLED_H  64
#define OLED_ADDR 0x3C
Adafruit_SSD1306 display(OLED_W, OLED_H, &Wire, -1);

// ---- Buzzer ----
#define BUZZER 27

// ---- Chống đọc lặp ----
String lastUid = "";
unsigned long lastRead = 0;

void setup() {
  Serial.begin(115200);
  pinMode(BUZZER, OUTPUT);
  digitalWrite(BUZZER, LOW);

  // OLED
  Wire.begin(I2C_SDA, I2C_SCL);
  if (!display.begin(SSD1306_SWITCHCAPVCC, OLED_ADDR)) {
    Serial.println("Khong tim thay OLED");
  }

  // In thông tin nhận diện thiết bị + hiện lên OLED để biết board nào
  Serial.println("Thiet bi : " + String(DEVICE_ID));
  Serial.println("MAC      : " + WiFi.macAddress());
  showBootInfo();
  delay(2000);

  // PN532
  nfc.begin();
  uint32_t ver = nfc.getFirmwareVersion();
  if (!ver) {
    Serial.println("Khong tim thay PN532 - kiem tra chan & che do SPI");
    showMessage("Loi PN532!", "Kiem tra day");
    while (1) delay(1000);
  }
  nfc.SAMConfig();
  Serial.println("PN532 san sang");

  // WiFi
  showMessage("Ket noi WiFi...", DEVICE_ID);
  WiFi.begin(WIFI_SSID, WIFI_PASS);
  unsigned long t0 = millis();
  while (WiFi.status() != WL_CONNECTED && millis() - t0 < 20000) {
    delay(300); Serial.print(".");
  }
  if (WiFi.status() == WL_CONNECTED) {
    Serial.println("\nWiFi OK: " + WiFi.localIP().toString());
    showMessage("San sang", DEVICE_ID);
  } else {
    Serial.println("\nWiFi that bai");
    showMessage("WiFi loi", DEVICE_ID);
  }
}

void loop() {
  uint8_t uid[7];
  uint8_t uidLength;

  // chờ thẻ tối đa 500ms
  if (!nfc.readPassiveTargetID(PN532_MIFARE_ISO14443A, uid, &uidLength, 500)) return;

  String uidStr = "";
  for (uint8_t i = 0; i < uidLength; i++) {
    if (uid[i] < 0x10) uidStr += "0";
    uidStr += String(uid[i], HEX);
  }
  uidStr.toUpperCase();

  // chống đọc lặp trong 3 giây
  if (uidStr == lastUid && millis() - lastRead < 3000) { delay(200); return; }
  lastUid = uidStr;
  lastRead = millis();

  Serial.println("UID: " + uidStr);
  guiDiemDanh(uidStr);
  delay(500);
}

void guiDiemDanh(const String& uid) {
  if (WiFi.status() != WL_CONNECTED) {
    showMessage("Mat WiFi", DEVICE_ID);
    beep(3, 120, 120);
    return;
  }

  HTTPClient http;
  http.begin(BACKEND_URL);
  http.addHeader("Content-Type", "application/json");

  JsonDocument body;
  body["uid"] = uid;
  body["deviceId"] = DEVICE_ID;
  String payload;
  serializeJson(body, payload);

  int code = http.POST(payload);
  if (code == 200) {
    JsonDocument res;
    deserializeJson(res, http.getString());
    String ketQua = res["ketQua"] | "";
    String ten    = res["tenSinhVien"] | "";
    Serial.println("Ket qua: " + ketQua);

    if (ketQua == "co_mat") {
      showMessage("Co mat", ten);
      beep(2, 90, 80);                 // 2 bip ngan: thanh cong
    } else if (ketQua == "di_muon") {
      showMessage("Di muon", ten);
      beep(2, 90, 80);
    } else if (ketQua == "da_diem_danh") {
      showMessage("Da diem danh", ten);
      beep(1, 500, 0);                 // 1 bip dai: da diem danh
    } else if (ketQua == "ngoai_gio") {
      showMessage("Chua toi gio", ten);
      beep(3, 120, 120);
    } else {                            // the_la hoac khac
      showMessage("The khong hop le", "");
      beep(3, 120, 120);               // 3 bip ngan: loi / the la
    }
    delay(1500);
    showMessage("San sang", DEVICE_ID); // về màn chờ, vẫn hiện phòng
  } else {
    Serial.println("Loi HTTP: " + String(code));
    showMessage("Loi ket noi", String(code));
    beep(3, 120, 120);
    delay(1500);
    showMessage("San sang", DEVICE_ID);
  }
  http.end();
}

// Còi passive buzzer: kêu count lần
void beep(int count, int onMs, int offMs) {
    for (int i = 0; i < count; i++) {
        tone(BUZZER, 3000);
        delay(onMs);

        noTone(BUZZER);
        if (offMs > 0) delay(offMs);
    }
}

// Màn hình khởi động: hiện DEVICE_ID lớn + MAC để nhận diện board
void showBootInfo() {
  display.clearDisplay();
  display.setTextColor(SSD1306_WHITE);
  display.setTextSize(1);
  display.setCursor(0, 0);
  display.println("DIEM DANH RFID");
  display.drawFastHLine(0, 11, OLED_W, SSD1306_WHITE);
  display.setTextSize(2);
  display.setCursor(0, 18);
  display.println(DEVICE_ID);
  display.setTextSize(1);
  display.setCursor(0, 42);
  display.println("MAC:");
  display.setCursor(0, 53);
  display.println(WiFi.macAddress());
  display.display();
}

// Hiển thị 2 dòng lên OLED (dùng chữ KHONG DAU)
void showMessage(const String& line1, const String& line2) {
  display.clearDisplay();
  display.setTextColor(SSD1306_WHITE);
  display.setTextSize(1);
  display.setCursor(0, 0);
  display.println("DIEM DANH RFID");
  display.drawFastHLine(0, 11, OLED_W, SSD1306_WHITE);
  display.setTextSize(2);
  display.setCursor(0, 20);
  display.println(line1);
  display.setTextSize(1);
  display.setCursor(0, 50);
  display.println(line2);
  display.display();
}
