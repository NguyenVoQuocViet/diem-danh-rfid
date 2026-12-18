
/*
 * HỆ THỐNG ĐIỂM DANH RFID - ESP32 + PN532 (SPI) + OLED SSD1306 + Buzzer
 */

#include <WiFi.h>
#include <HTTPClient.h>
#include <WiFiClientSecure.h>
#include <Wire.h>
#include <SPI.h>
#include <Adafruit_PN532.h>
#include <Adafruit_GFX.h>
#include <Adafruit_SSD1306.h>
#include <ArduinoJson.h>

//  CẤU HÌNH   
#include "secrets.h"

const char* BACKEND_URL = "https://your-backend.example.com/api/attendance";
const char* DEVICE_ID   = "ESP_G3104";
//     ==========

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
#define BUZZER 17

// ---- Chống đọc thẻ lặp ----
String lastUid = "";
unsigned long lastRead = 0;

//  SETUP   
// Khởi tạo Serial, OLED, PN532, kết nối WiFi và chuẩn bị thiết bị điểm danh.
void setup() {
  Serial.begin(115200);

  pinMode(BUZZER, OUTPUT);
  digitalWrite(BUZZER, LOW);

  // Khởi tạo OLED
  Wire.begin(I2C_SDA, I2C_SCL);
  Wire.setClock(100000);

  if (!display.begin(SSD1306_SWITCHCAPVCC, OLED_ADDR)) {
    Serial.println("Khong tim thay OLED");
  }

  // Hiển thị thông tin nhận diện thiết bị
  Serial.println("Thiet bi : " + String(DEVICE_ID));
  Serial.println("MAC      : " + WiFi.macAddress());

  showBootInfo();
  delay(2000);

  // Khởi tạo PN532 và kiểm tra kết nối
  nfc.begin();

  uint32_t ver = nfc.getFirmwareVersion();

  if (!ver) {
    Serial.println("Khong tim thay PN532 - kiem tra chan & che do SPI");
    showMessage("Loi PN532!", "Kiem tra day");

    while (1) delay(1000);
  }

  nfc.SAMConfig();
  Serial.println("PN532 san sang");

  // Kết nối WiFi
  showSmallMessage("Ket noi WiFi...", DEVICE_ID);

  WiFi.begin(WIFI_SSID, WIFI_PASS);

  unsigned long t0 = millis();

  while (WiFi.status() != WL_CONNECTED && millis() - t0 < 20000) {
    delay(300);
    Serial.print(".");
  }

  if (WiFi.status() == WL_CONNECTED) {
    Serial.println("\nWiFi OK: " + WiFi.localIP().toString());
    showMessage("San sang", DEVICE_ID);
  } else {
    Serial.println("\nWiFi that bai");
    showMessage("WiFi loi", DEVICE_ID);
  }
}

//  LOOP   
// Liên tục kiểm tra thẻ RFID, đọc UID và gửi thông tin điểm danh lên backend.
void loop() {
  uint8_t uid[7];
  uint8_t uidLength;

  // Chờ thẻ RFID trong tối đa 500ms
  if (!nfc.readPassiveTargetID(PN532_MIFARE_ISO14443A, uid, &uidLength, 500)) {
    return;
  }

  // Chuyển UID sang chuỗi HEX
  String uidStr = "";

  for (uint8_t i = 0; i < uidLength; i++) {
    if (uid[i] < 0x10) uidStr += "0";
    uidStr += String(uid[i], HEX);
  }

  uidStr.toUpperCase();

  // Chống đọc lặp cùng một thẻ trong vòng 3 giây
  if (uidStr == lastUid && millis() - lastRead < 3000) {
    delay(200);
    return;
  }

  lastUid = uidStr;
  lastRead = millis();

  Serial.println("UID: " + uidStr);

  // Gửi UID lên backend để xử lý điểm danh
  guiDiemDanh(uidStr);

  delay(500);
}

//  GỬI ĐIỂM DANH   
// Gửi UID và mã thiết bị đến API, nhận kết quả điểm danh và hiển thị lên OLED.
void guiDiemDanh(const String& uid) {

  // Kiểm tra trạng thái WiFi trước khi gửi dữ liệu
  if (WiFi.status() != WL_CONNECTED) {
    showMessage("Mat WiFi", DEVICE_ID);
    beep(3, 120, 120);
    return;
  }

  // Khởi tạo kết nối HTTP hoặc HTTPS
  WiFiClientSecure clientHttps;
  clientHttps.setInsecure();

  WiFiClient clientHttp;
  HTTPClient http;

  http.setTimeout(10000);

  if (String(BACKEND_URL).startsWith("https")) {
    http.begin(clientHttps, BACKEND_URL);
  } else {
    http.begin(clientHttp, BACKEND_URL);
  }

  http.addHeader("Content-Type", "application/json");

  // Tạo dữ liệu JSON gồm UID và mã thiết bị
  JsonDocument body;

  body["uid"] = uid;
  body["deviceId"] = DEVICE_ID;

  String payload;
  serializeJson(body, payload);

  // Gửi yêu cầu POST đến backend
  int code = http.POST(payload);

  if (code == 200) {

    // Đọc và phân tích dữ liệu JSON trả về
    JsonDocument res;
    deserializeJson(res, http.getString());

    String ketQua = res["ketQua"] | "";
    String ten = res["tenSinhVien"] | "";

    Serial.println("Ket qua: " + ketQua);

    // Xử lý kết quả điểm danh
    if (ketQua == "co_mat") {
      showMessage("Co mat", ten);
      beep(2, 90, 80);

    } else if (ketQua == "di_muon") {
      showMessage("Di muon", ten);
      beep(2, 90, 80);

    } else if (ketQua == "da_diem_danh") {
      showMessage("Da diem danh", ten);
      beep(1, 500, 0);

    } else if (ketQua == "ngoai_gio") {
      showMessage("Chua toi gio", ten);
      beep(3, 120, 120);

    } else {
      showMessage("The khong hop le", "");
      beep(3, 120, 120);
    }

    // Chờ hiển thị kết quả rồi quay về màn hình sẵn sàng
    delay(1500);
    showMessage("San sang", DEVICE_ID);

  } else {

    // Xử lý khi backend trả về lỗi HTTP
    Serial.println("Loi HTTP: " + String(code));

    showMessage("Loi ket noi", String(code));
    beep(3, 120, 120);

    delay(1500);
    showMessage("San sang", DEVICE_ID);
  }

  // Giải phóng kết nối HTTP
  http.end();
}

//  BUZZER   
// Phát âm thanh thông báo với số lần, thời gian kêu và thời gian nghỉ tùy chỉnh.
void beep(int count, int onMs, int offMs) {
  for (int i = 0; i < count; i++) {
    tone(BUZZER, 3000);
    delay(onMs);

    noTone(BUZZER);

    if (offMs > 0) {
      delay(offMs);
    }
  }
}

//  MÀN HÌNH KHỞI ĐỘNG   
// Hiển thị tên hệ thống, mã thiết bị và địa chỉ MAC khi ESP32 khởi động.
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

//  HIỂN THỊ THÔNG BÁO   
// Hiển thị thông báo chính và thông tin phụ.
// Tự động giảm kích thước chữ nếu nội dung vượt quá chiều rộng OLED.

void showMessage(const String& line1, const String& line2) {
  display.clearDisplay();
  display.setTextColor(SSD1306_WHITE);
  display.setTextWrap(false);

  // Tiêu đề
  display.setTextSize(1);
  display.setCursor(0, 0);
  display.println("DIEM DANH RFID");
  display.drawFastHLine(0, 11, OLED_W, SSD1306_WHITE);

  // Thông báo chính
  display.setTextSize(2);

  int16_t x, y;
  uint16_t w, h;
  display.getTextBounds(line1, 0, 0, &x, &y, &w, &h);

  if (w <= 124) {
    display.setCursor((OLED_W - w) / 2, 25);
    display.print(line1);
  } else {
    // Chia thông báo thành 2 dòng tại khoảng trắng gần giữa
    int pos = line1.lastIndexOf(' ', line1.length() / 2);
    if (pos < 0) pos = line1.length() / 2;

    String dong1 = line1.substring(0, pos);
    String dong2 = line1.substring(pos + 1);

    display.getTextBounds(dong1, 0, 0, &x, &y, &w, &h);
    display.setCursor((OLED_W - w) / 2, 15);
    display.print(dong1);

    display.getTextBounds(dong2, 0, 0, &x, &y, &w, &h);
    display.setCursor((OLED_W - w) / 2, 32);
    display.print(dong2);
  }

  // Thông tin phụ
  display.setTextSize(1);
  display.setCursor(0, 53);
  display.print(line2.substring(0, 21));

  display.display();
}

//  HIỂN THỊ THÔNG BÁO NHỎ
// Hiển thị thông báo với cỡ chữ nhỏ, dùng khi đang kết nối WiFi.
void showSmallMessage(const String& line1, const String& line2) {
  display.clearDisplay();
  display.setTextColor(SSD1306_WHITE);

  // Tiêu đề hệ thống
  display.setTextSize(1);
  display.setCursor(0, 0);
  display.println("DIEM DANH RFID");

  display.drawFastHLine(0, 11, OLED_W, SSD1306_WHITE);

  // Hiển thị thông báo kết nối với cỡ chữ nhỏ
  display.setTextSize(1);
  display.setCursor(0, 25);
  display.println(line1);

  // Hiển thị mã thiết bị
  display.setCursor(0, 42);
  display.println(line2);

  display.display();
}
