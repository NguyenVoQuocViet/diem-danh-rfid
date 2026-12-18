using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using WebDiemDanhRFID.Dtos;
using WebDiemDanhRFID.Models;

namespace WebDiemDanhRFID.Services
{
    // Xuất Excel bằng thư viện ClosedXML, xuất PDF bằng thư viện QuestPDF.
    public class XuatBaoCaoService : IXuatBaoCaoService
    {
        // Excel

        public byte[] TaoFileExcel(ThongKeChiTietDto duLieu)
        {
            using var workbook = new XLWorkbook();

            TaoSheetTongHop(workbook, duLieu);
            TaoSheetDiemDanh(workbook, duLieu);

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        // Sheet 1: mỗi dòng là một sinh viên với số có mặt / đi muộn / vắng / %
        private void TaoSheetTongHop(XLWorkbook workbook, ThongKeChiTietDto duLieu)
        {
            var sheet = workbook.Worksheets.Add("Tổng hợp");
            int dong = GhiThongTinLop(sheet, duLieu.Lop);

            string[] tieuDe = { "STT", "MSSV", "Họ tên", "Lớp", "Có mặt", "Đi muộn", "Vắng", "Tổng buổi", "% chuyên cần", "Ghi chú" };
            for (int i = 0; i < tieuDe.Length; i++)
            {
                sheet.Cell(dong, i + 1).Value = tieuDe[i];
            }
            DinhDangDongTieuDe(sheet.Range(dong, 1, dong, tieuDe.Length));
            int dongTieuDe = dong;

            int stt = 1;
            foreach (var sv in duLieu.SinhViens)
            {
                dong++;
                sheet.Cell(dong, 1).Value = stt;
                sheet.Cell(dong, 2).Value = sv.MSSV;
                sheet.Cell(dong, 3).Value = sv.HoTen;
                sheet.Cell(dong, 4).Value = sv.MaLop ?? "";
                sheet.Cell(dong, 5).Value = sv.SoCoMat;
                sheet.Cell(dong, 6).Value = sv.SoDiMuon;
                sheet.Cell(dong, 7).Value = sv.SoVang;
                sheet.Cell(dong, 8).Value = sv.TongBuoi;
                sheet.Cell(dong, 9).Value = sv.PhanTramChuyenCan / 100.0;
                sheet.Cell(dong, 9).Style.NumberFormat.Format = "0%";
                sheet.Cell(dong, 10).Value = GhiChuSinhVien(sv);

                if (sv.VuotNguong)
                {
                    sheet.Range(dong, 1, dong, tieuDe.Length).Style.Font.FontColor = XLColor.FromHtml("#B91C1C");
                }
                stt++;
            }

            KeVienBang(sheet.Range(dongTieuDe, 1, dong, tieuDe.Length));
            // Tự chỉnh độ rộng cột theo nội dung bảng (bỏ qua mấy dòng tiêu đề dài ở trên)
            sheet.Columns(1, tieuDe.Length).AdjustToContents(dongTieuDe, dong);
        }

        // Sheet 2: bảng sinh viên × buổi, mỗi ô là C (có mặt) / M (đi muộn) / V (vắng)
        private void TaoSheetDiemDanh(XLWorkbook workbook, ThongKeChiTietDto duLieu)
        {
            var sheet = workbook.Worksheets.Add("Điểm danh");
            int dong = GhiThongTinLop(sheet, duLieu.Lop);

            sheet.Cell(dong, 1).Value = "C = có mặt, M = đi muộn, V = vắng, ô trống = chưa có bản ghi";
            sheet.Cell(dong, 1).Style.Font.Italic = true;
            dong += 2;

            // Dòng tiêu đề: STT, MSSV, Họ tên, rồi mỗi buổi một cột
            int dongTieuDe = dong;
            sheet.Cell(dong, 1).Value = "STT";
            sheet.Cell(dong, 2).Value = "MSSV";
            sheet.Cell(dong, 3).Value = "Họ tên";
            int cot = 4;
            foreach (var buoi in duLieu.BuoiHocs)
            {
                sheet.Cell(dong, cot).Value = buoi.Ngay.ToString("dd/MM") + "\n" + GioVietNam.TenThu(buoi.Thu);
                sheet.Cell(dong, cot).Style.Alignment.WrapText = true;
                cot++;
            }
            int cotCuoi = cot - 1;
            if (cotCuoi < 3)
            {
                cotCuoi = 3;
            }
            DinhDangDongTieuDe(sheet.Range(dong, 1, dong, cotCuoi));

            // Gom bản ghi điểm danh vào Dictionary để tra nhanh theo (MSSV, mã buổi)
            var traCuu = new Dictionary<string, TrangThaiDiemDanh>();
            foreach (var dd in duLieu.ChiTiet)
            {
                traCuu[dd.MSSV + "|" + dd.MaBuoiHoc] = dd.TrangThai;
            }

            int stt = 1;
            foreach (var sv in duLieu.SinhViens)
            {
                dong++;
                sheet.Cell(dong, 1).Value = stt;
                sheet.Cell(dong, 2).Value = sv.MSSV;
                sheet.Cell(dong, 3).Value = sv.HoTen;

                cot = 4;
                foreach (var buoi in duLieu.BuoiHocs)
                {
                    string khoa = sv.MSSV + "|" + buoi.MaBuoiHoc;
                    if (traCuu.ContainsKey(khoa))
                    {
                        var o = sheet.Cell(dong, cot);
                        TrangThaiDiemDanh trangThai = traCuu[khoa];
                        if (trangThai == TrangThaiDiemDanh.CoMat)
                        {
                            o.Value = "C";
                        }
                        else if (trangThai == TrangThaiDiemDanh.DiMuon)
                        {
                            o.Value = "M";
                            o.Style.Font.FontColor = XLColor.FromHtml("#A16207");
                        }
                        else
                        {
                            o.Value = "V";
                            o.Style.Font.FontColor = XLColor.FromHtml("#B91C1C");
                            o.Style.Font.Bold = true;
                        }
                    }
                    sheet.Cell(dong, cot).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    cot++;
                }
                stt++;
            }

            KeVienBang(sheet.Range(dongTieuDe, 1, dong, cotCuoi));
            sheet.Columns(1, 3).AdjustToContents(dongTieuDe, dong);
            for (int c = 4; c <= cotCuoi; c++)
            {
                sheet.Column(c).Width = 8;
            }
            sheet.Row(dongTieuDe).Height = 30;
            // Cố định 3 cột đầu và dòng tiêu đề khi cuộn
            sheet.SheetView.Freeze(dongTieuDe, 3);
        }

        // Ghi tên lớp, giảng viên... ở đầu sheet. Trả về số dòng kế tiếp để ghi bảng.
        private int GhiThongTinLop(IXLWorksheet sheet, ThongKeLopHocPhan lop)
        {
            sheet.Cell(1, 1).Value = "DANH SÁCH ĐIỂM DANH — " + lop.TenHP;
            sheet.Cell(1, 1).Style.Font.Bold = true;
            sheet.Cell(1, 1).Style.Font.FontSize = 14;

            sheet.Cell(2, 1).Value = "Lớp học phần: " + lop.MaLHP + (lop.Nhom != null ? " | Nhóm " + lop.Nhom : "");
            sheet.Cell(3, 1).Value = "Giảng viên: " + (lop.GiangVien ?? "—");
            sheet.Cell(4, 1).Value = "Sĩ số: " + lop.SiSo + " | Số buổi đã đóng: " + lop.SoBuoiDaDong
                                     + " | Ngưỡng vắng tối đa: " + lop.NguongVangToiDa + " buổi";
            sheet.Cell(5, 1).Value = "Ngày xuất: " + GioVietNam.BayGio().ToString("dd/MM/yyyy HH:mm");
            return 7;
        }

        private void DinhDangDongTieuDe(IXLRange vung)
        {
            vung.Style.Font.Bold = true;
            vung.Style.Fill.BackgroundColor = XLColor.FromHtml("#F5F5F4");
            vung.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        }

        private void KeVienBang(IXLRange vung)
        {
            vung.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            vung.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        }

        // PDF

        public byte[] TaoFilePdf(ThongKeChiTietDto duLieu)
        {
            var lop = duLieu.Lop;

            var taiLieu = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(36);
                    // Font mặc định của QuestPDF (Lato, đóng gói sẵn trong thư viện) có đủ dấu tiếng Việt,
                    // nên chạy được cả trên Azure mà không cần cài font.
                    page.DefaultTextStyle(x => x.FontSize(10));

                    // Đầu trang: tên lớp + thông tin chung
                    page.Header().PaddingBottom(12).Column(col =>
                    {
                        col.Item().Text("DANH SÁCH ĐIỂM DANH").FontSize(9).FontColor(Colors.Grey.Darken1);
                        col.Item().Text(lop.TenHP).FontSize(16).Bold();
                        col.Item().Text("Lớp học phần: " + lop.MaLHP + (lop.Nhom != null ? " | Nhóm " + lop.Nhom : "")
                                        + " | Giảng viên: " + (lop.GiangVien ?? "—"));
                        col.Item().Text("Sĩ số: " + lop.SiSo + " | Buổi đã đóng: " + lop.SoBuoiDaDong
                                        + " | Ngưỡng vắng: " + lop.NguongVangToiDa + " buổi"
                                        + " | Chuyên cần TB: " + lop.PhanTramChuyenCan + "%"
                                        + " | SV vượt ngưỡng: " + lop.SoSinhVienVuotNguong);
                    });

                    // Nội dung: bảng sinh viên
                    page.Content().Table(table =>
                    {
                        table.ColumnsDefinition(cot =>
                        {
                            cot.ConstantColumn(28);  // STT
                            cot.ConstantColumn(70);  // MSSV
                            cot.RelativeColumn();    // Họ tên
                            cot.ConstantColumn(42);  // Có mặt
                            cot.ConstantColumn(48);  // Đi muộn
                            cot.ConstantColumn(36);  // Vắng
                            cot.ConstantColumn(44);  // %
                            cot.ConstantColumn(110); // Ghi chú
                        });

                        table.Header(header =>
                        {
                            string[] tieuDe = { "STT", "MSSV", "Họ tên", "Có mặt", "Đi muộn", "Vắng", "%", "Ghi chú" };
                            for (int i = 0; i < tieuDe.Length; i++)
                            {
                                var o = header.Cell().BorderBottom(1).BorderColor(Colors.Grey.Darken1).PaddingVertical(4);
                                if (i >= 3 && i <= 6)
                                {
                                    o = o.AlignRight();   // cột số căn phải cho thẳng hàng với số liệu
                                }
                                else if (i == 7)
                                {
                                    o = o.PaddingLeft(8);
                                }
                                o.Text(tieuDe[i]).Bold();
                            }
                        });

                        int stt = 1;
                        foreach (var sv in duLieu.SinhViens)
                        {
                            string mau = Colors.Black;
                            if (sv.VuotNguong)
                            {
                                mau = "#B91C1C";
                            }

                            table.Cell().Element(OBang).Text(stt.ToString()).FontColor(mau);
                            table.Cell().Element(OBang).Text(sv.MSSV).FontColor(mau);
                            table.Cell().Element(OBang).Text(sv.HoTen).FontColor(mau);
                            table.Cell().Element(OBang).AlignRight().Text(sv.SoCoMat.ToString()).FontColor(mau);
                            table.Cell().Element(OBang).AlignRight().Text(sv.SoDiMuon.ToString()).FontColor(mau);
                            table.Cell().Element(OBang).AlignRight().Text(sv.SoVang.ToString()).FontColor(mau);
                            table.Cell().Element(OBang).AlignRight().Text(sv.PhanTramChuyenCan + "%").FontColor(mau);
                            table.Cell().Element(OBang).PaddingLeft(8).Text(GhiChuSinhVien(sv)).FontColor(mau);
                            stt++;
                        }
                    });

                    // Chân trang: ngày xuất + số trang
                    page.Footer().Row(row =>
                    {
                        row.RelativeItem().Text("Xuất lúc " + GioVietNam.BayGio().ToString("dd/MM/yyyy HH:mm")
                                                + " | % = (có mặt + đi muộn) ÷ số buổi đã điểm danh")
                                          .FontSize(8).FontColor(Colors.Grey.Darken1);
                        row.ConstantItem(60).AlignRight().Text(text =>
                        {
                            text.DefaultTextStyle(x => x.FontSize(8).FontColor(Colors.Grey.Darken1));
                            text.Span("Trang ");
                            text.CurrentPageNumber();
                            text.Span("/");
                            text.TotalPages();
                        });
                    });
                });
            });

            return taiLieu.GeneratePdf();
        }

        // Kiểu chung cho một ô trong bảng PDF: kẻ dòng mảnh bên dưới
        private static IContainer OBang(IContainer o)
        {
            return o.BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(3);
        }

        // Hàm hỗ trợ

        private static string GhiChuSinhVien(ThongKeSinhVien sv)
        {
            if (sv.VuotNguong)
            {
                return "Vượt ngưỡng vắng";
            }
            if (sv.SapVuotNguong)
            {
                return "Sắp chạm ngưỡng";
            }
            return "";
        }
    }
}
