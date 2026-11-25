using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using DAL;
using DTO;

namespace BUS
{
    public interface IDeThiBUS
    {
        Task<List<DotThi>> LayDanhSachDotThiAsync();
        Task<(bool ThanhCong, string ThongBao)> TaoDotThiAsync(DotThi dotThi);
        Task<(bool ThanhCong, string ThongBao)> CapNhatTrangThaiDotThiAsync(int dotThiId, string trangThaiMoi);
        Task<List<DeThiGoc>> LayDanhSachDeThiGocAsync();
        Task<DeThiGoc?> LayChiTietDeThiGocAsync(int id);
        Task<(bool ThanhCong, string ThongBao, int? DeThiGocId)> TaoDeThiTuDongAsync(int maTranId, int? dotThiId, string tenDeThi, string hocKy, int nguoiTaoId);
        Task<(bool ThanhCong, string ThongBao)> KhoaDeGocAsync(int deThiGocId);
        Task<(bool ThanhCong, string ThongBao)> LuuTruDeThiAsync(int deThiGocId);
        Task<(bool ThanhCong, string ThongBao)> TronDeThiAsync(int deThiGocId, int soLuongMaDe, int maDeBatDau);
        Task<byte[]?> XuatGoiDeThiZipAsync(int deThiGocId, string? matKhauFile);
        Task<List<BaoCaoKhaoThiDto>> ThongKeKhaoThiAsync();
    }

    public class DeThiBUS : IDeThiBUS
    {
        private readonly DeThiDAL _deThiDAL;
        private readonly MaTranDAL _maTranDAL;
        private readonly CauHoiDAL _cauHoiDAL;
        private readonly DanhMucDAL _danhMucDAL;

        public DeThiBUS(DeThiDAL deThiDAL, MaTranDAL maTranDAL, CauHoiDAL cauHoiDAL, DanhMucDAL danhMucDAL)
        {
            _deThiDAL = deThiDAL;
            _maTranDAL = maTranDAL;
            _cauHoiDAL = cauHoiDAL;
            _danhMucDAL = danhMucDAL;
        }

        public async Task<List<DotThi>> LayDanhSachDotThiAsync()
            => await _deThiDAL.LayDanhSachDotThiAsync();

        public async Task<(bool ThanhCong, string ThongBao)> TaoDotThiAsync(DotThi dotThi)
        {
            if (await _deThiDAL.KiemTraTonTaiMaDotThiAsync(dotThi.MaDotThi))
                return (false, "Mã đợt thi đã tồn tại.");
            if (dotThi.NgayKetThuc < dotThi.NgayBatDau)
                return (false, "Ngày kết thúc phải sau ngày bắt đầu.");

            await _deThiDAL.ThemDotThiAsync(dotThi);
            return (true, "Tạo đợt thi mới thành công!");
        }

        public async Task<(bool ThanhCong, string ThongBao)> CapNhatTrangThaiDotThiAsync(int dotThiId, string trangThaiMoi)
        {
            var dotThi = await _deThiDAL.LayDotThiTheoIdAsync(dotThiId);
            if (dotThi == null) return (false, "Không tìm thấy đợt thi.");

            await _deThiDAL.CapNhatTrangThaiDotThiAsync(dotThiId, trangThaiMoi);
            return (true, trangThaiMoi == "DaKetThuc" ? "Đã đóng đợt thi." : "Đã mở lại đợt thi.");
        }

        public async Task<List<DeThiGoc>> LayDanhSachDeThiGocAsync()
            => await _deThiDAL.LayDanhSachDeThiGocAsync();

        public async Task<DeThiGoc?> LayChiTietDeThiGocAsync(int id)
            => await _deThiDAL.LayChiTietDeThiGocAsync(id);

        public async Task<(bool ThanhCong, string ThongBao, int? DeThiGocId)> TaoDeThiTuDongAsync(int maTranId, int? dotThiId, string tenDeThi, string hocKy, int nguoiTaoId)
        {
            var maTran = await _maTranDAL.LayChiTietMaTranAsync(maTranId);
            if (maTran == null) return (false, "Không tìm thấy ma trận đề thi.", null);
            if (maTran.TrangThai != "DaDuyet") return (false, "Chỉ được rút trích đề từ ma trận đã phê duyệt.", null);

            if (dotThiId.HasValue)
            {
                var dotThi = await _deThiDAL.LayDotThiTheoIdAsync(dotThiId.Value);
                if (dotThi == null || dotThi.TrangThai != "DangMo")
                    return (false, "Đợt thi không tồn tại hoặc đã đóng.", null);
                if (dotThi.CanBoPhuTrachId != nguoiTaoId)
                    return (false, "Bạn không được phân công phụ trách đợt thi này.", null);
                if (string.IsNullOrWhiteSpace(hocKy))
                    hocKy = $"{dotThi.HocKy} {dotThi.NamHoc}";
            }

            var danhSachDuocChon = new List<(CauHoi CauHoi, decimal Diem)>();
            var daChonIds = new HashSet<int>();
            // Lấy thống kê tần suất sử dụng câu hỏi của môn này (ưu tiên tránh trùng trong cùng đợt thi và đề thi gần đây)
            var tanSuatSuDung = await _deThiDAL.LaySoLanSuDungCauHoiTrongMonAsync(maTran.MonHocId, dotThiId);

            foreach (var tieuChi in maTran.ChiTietMaTrans)
            {
                var cauHoiKhaDung = await _cauHoiDAL.LayDanhSachCauHoiTheoDieuKienAsync(
                    tieuChi.ChuongId, tieuChi.LoaiCauHoi, tieuChi.MucDo, "DaDuyet");

                // Lọc bỏ những câu đã chọn trong cùng đề này
                cauHoiKhaDung = cauHoiKhaDung.Where(c => !daChonIds.Contains(c.Id)).ToList();

                if (cauHoiKhaDung.Count < tieuChi.SoLuongCau)
                {
                    return (false, $"Ngân hàng không đủ câu hỏi đã duyệt không trùng lặp ở '{tieuChi.Chuong?.TenChuong}' ({tieuChi.LoaiCauHoi} - {tieuChi.MucDo}). Cần {tieuChi.SoLuongCau}, hiện khả dụng {cauHoiKhaDung.Count}.", null);
                }

                // Ưu tiên: câu chưa xuất hiện trong đợt thi -> ít xuất hiện nhất trong môn -> ngẫu nhiên
                var ngauNhien = cauHoiKhaDung
                    .OrderBy(c => tanSuatSuDung.TryGetValue(c.Id, out var stat) ? stat.SoLanTrongDot : 0)
                    .ThenBy(c => tanSuatSuDung.TryGetValue(c.Id, out var stat) ? stat.TongSoLan : 0)
                    .ThenBy(_ => Random.Shared.Next())
                    .Take(tieuChi.SoLuongCau);
                foreach (var ch in ngauNhien)
                {
                    daChonIds.Add(ch.Id);
                    danhSachDuocChon.Add((ch, tieuChi.DiemMoiCau));
                }
            }

            var sapXep = danhSachDuocChon
                .OrderBy(x => x.CauHoi.LoaiCauHoi == "TracNghiem" ? 1 : 2)
                .ToList();

            var tienToCfg = await _danhMucDAL.LayCauHinhTheoMaAsync("TIEN_TO_MA_DE_GOC");
            string tienTo = tienToCfg?.GiaTri ?? "DG";

            var deGoc = new DeThiGoc
            {
                MaDeGoc = $"{tienTo}-{DateTime.Now:yyyyMMdd-HHmmss}",
                TenDeThi = tenDeThi,
                HocKy = hocKy,
                HinhThucThi = maTran.HinhThucThi,
                ThoiGianLamBai = maTran.ThoiGianLamBai,
                TongDiem = maTran.TongDiem,
                TrangThai = "BanThao",
                MaTranId = maTran.Id,
                MonHocId = maTran.MonHocId,
                DotThiId = dotThiId,
                NguoiTaoId = nguoiTaoId,
                NgayTao = DateTime.Now
            };

            var chiTiets = new List<ChiTietDeThiGoc>();
            for (int i = 0; i < sapXep.Count; i++)
            {
                chiTiets.Add(new ChiTietDeThiGoc
                {
                    CauHoiId = sapXep[i].CauHoi.Id,
                    PhanThi = sapXep[i].CauHoi.LoaiCauHoi,
                    ThuTuCauHoi = i + 1,
                    DiemCauHoi = sapXep[i].Diem
                });
            }

            int newId = await _deThiDAL.TaoDeThiGocAsync(deGoc, chiTiets);
            return (true, $"Khởi tạo đề thi gốc {deGoc.MaDeGoc} thành công!", newId);
        }

        public async Task<(bool ThanhCong, string ThongBao)> KhoaDeGocAsync(int deThiGocId)
        {
            var deGoc = await _deThiDAL.LayChiTietDeThiGocAsync(deThiGocId);
            if (deGoc == null) return (false, "Không tìm thấy đề thi gốc.");
            await _deThiDAL.CapNhatTrangThaiDeGocAsync(deThiGocId, "DaKhoa");
            return (true, "Đã khóa cố định danh sách câu hỏi của đề thi gốc.");
        }

        public async Task<(bool ThanhCong, string ThongBao)> LuuTruDeThiAsync(int deThiGocId)
        {
            var deGoc = await _deThiDAL.LayChiTietDeThiGocAsync(deThiGocId);
            if (deGoc == null) return (false, "Không tìm thấy đề thi gốc.");
            if (deGoc.TrangThai != "DaXuatBan")
                return (false, "Chỉ có thể chuyển sang Lưu trữ lịch sử sau khi đề thi đã được xuất bản.");

            await _deThiDAL.CapNhatTrangThaiDeGocAsync(deThiGocId, "LuuTru");
            return (true, "Đã chuyển đề thi sang trạng thái Lưu trữ lịch sử.");
        }

        public async Task<(bool ThanhCong, string ThongBao)> TronDeThiAsync(int deThiGocId, int soLuongMaDe, int maDeBatDau)
        {
            var maxCfg = await _danhMucDAL.LayCauHinhTheoMaAsync("SO_MA_DE_TOI_DA");
            int maxMaDe = int.TryParse(maxCfg?.GiaTri, out var mVal) ? mVal : 12;

            if (soLuongMaDe <= 0 || soLuongMaDe > maxMaDe)
                return (false, $"Số lượng mã đề phụ phải từ 1 đến {maxMaDe} (theo cấu hình hệ thống).");

            var deGoc = await _deThiDAL.LayChiTietDeThiGocAsync(deThiGocId);
            if (deGoc == null) return (false, "Không tìm thấy đề thi gốc.");
            if (deGoc.ChiTietDeThiGocs == null || !deGoc.ChiTietDeThiGocs.Any())
                return (false, "Đề thi gốc chưa có câu hỏi nào để trộn.");
            if (deGoc.TrangThai == "DaXuatBan" || deGoc.TrangThai == "LuuTru")
                return (false, "Đề thi đã xuất bản in sao, không được phép trộn lại làm sai lệch bảng đáp án.");

            var cauHoiIds = deGoc.ChiTietDeThiGocs.Select(c => c.CauHoiId).ToList();
            var mapDapAnTn = await _deThiDAL.LayMapDapAnTracNghiemAsync(cauHoiIds);

            var dsTnGoc = deGoc.ChiTietDeThiGocs.Where(c => c.PhanThi == "TracNghiem").ToList();
            var dsTlGoc = deGoc.ChiTietDeThiGocs.Where(c => c.PhanThi == "TuLuan").OrderBy(c => c.ThuTuCauHoi).ToList();

            var dsMaDePhu = new List<MaDePhu>();

            for (int m = 0; m < soLuongMaDe; m++)
            {
                var maDePhu = new MaDePhu
                {
                    MaDe = (maDeBatDau + m).ToString(),
                    DeThiGocId = deGoc.Id,
                    NgayTao = DateTime.Now
                };

                var tnTron = dsTnGoc.OrderBy(_ => Random.Shared.Next()).ToList();
                int stt = 1;

                foreach (var item in tnTron)
                {
                    var dsDapAn = mapDapAnTn.ContainsKey(item.CauHoiId)
                        ? mapDapAnTn[item.CauHoiId].OrderBy(_ => Random.Shared.Next()).ToList()
                        : new List<DapAnTracNghiem>();

                    string thuTuDapAn = string.Join(",", dsDapAn.Select(d => d.ThuTuMacDinh));
                    int viTriDung = dsDapAn.FindIndex(d => d.LaDapAnDung);
                    string kyTuDung = viTriDung >= 0 ? ((char)('A' + viTriDung)).ToString() : "";

                    maDePhu.ChiTietDeThis.Add(new ChiTietDeThi
                    {
                        CauHoiId = item.CauHoiId,
                        PhanThi = "TracNghiem",
                        ThuTuCauHoi = stt++,
                        ThuTuDapAn = thuTuDapAn,
                        DapAnDungSauTron = kyTuDung,
                        DiemCauHoi = item.DiemCauHoi
                    });
                }

                foreach (var item in dsTlGoc)
                {
                    maDePhu.ChiTietDeThis.Add(new ChiTietDeThi
                    {
                        CauHoiId = item.CauHoiId,
                        PhanThi = "TuLuan",
                        ThuTuCauHoi = stt++,
                        ThuTuDapAn = null,
                        DapAnDungSauTron = null,
                        DiemCauHoi = item.DiemCauHoi
                    });
                }

                dsMaDePhu.Add(maDePhu);
            }

            await _deThiDAL.LuuCacMaDePhuAsync(deGoc.Id, dsMaDePhu);
            return (true, $"Đã trộn thành công {soLuongMaDe} mã đề phụ và sinh bảng đáp án đối chiếu!");
        }

        private static string EncodeHtml(string? text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            return WebUtility.HtmlEncode(text).Replace("\r\n", "<br/>").Replace("\n", "<br/>");
        }

        public async Task<byte[]?> XuatGoiDeThiZipAsync(int deThiGocId, string? matKhauFile)
        {
            var deGoc = await _deThiDAL.LayChiTietDeThiGocAsync(deThiGocId);
            if (deGoc == null) return null;

            var cauHoiIds = deGoc.ChiTietDeThiGocs.Select(c => c.CauHoiId).ToList();
            var mapTn = await _deThiDAL.LayMapDapAnTracNghiemAsync(cauHoiIds);
            var mapTl = await _deThiDAL.LayMapDapAnTuLuanAsync(cauHoiIds);

            using var memoryStream = new MemoryStream();
            using (var archive = new ZipArchive(memoryStream, ZipArchiveMode.Create, true))
            {
                foreach (var maDe in deGoc.MaDePhus.OrderBy(m => m.MaDe))
                {
                    var sb = new StringBuilder();
                    sb.Append("<html><head><meta charset='utf-8'></head><body style='font-family: Times New Roman; font-size: 13pt;'>");
                    sb.Append($"<h3 style='text-align:center'>TRƯỜNG ĐẠI HỌC LÂM NGHIỆP - ĐỀ THI KẾT THÚC HỌC PHẦN</h3>");
                    sb.Append($"<p style='text-align:center'><b>Môn học:</b> {EncodeHtml(deGoc.MonHoc?.TenMonHoc)} | <b>Thời gian:</b> {deGoc.ThoiGianLamBai} phút | <b>MÃ ĐỀ: {EncodeHtml(maDe.MaDe)}</b></p><hr/>");

                    var phanTn = maDe.ChiTietDeThis.Where(c => c.PhanThi == "TracNghiem").OrderBy(c => c.ThuTuCauHoi).ToList();
                    if (phanTn.Any())
                    {
                        sb.Append("<h4>PHẦN I: TRẮC NGHIỆM KHÁCH QUAN</h4>");
                        foreach (var ct in phanTn)
                        {
                            sb.Append($"<p><b>Câu {ct.ThuTuCauHoi} ({ct.DiemCauHoi:0.##}đ):</b> {EncodeHtml(ct.CauHoi?.NoiDung)}</p>");
                            if (mapTn.ContainsKey(ct.CauHoiId) && !string.IsNullOrEmpty(ct.ThuTuDapAn))
                            {
                                var thuTu = ct.ThuTuDapAn.Split(',').Select(int.Parse).ToList();
                                var gocList = mapTn[ct.CauHoiId];
                                sb.Append("<table style='width:100%; margin-bottom:10px;'><tr>");
                                for (int i = 0; i < thuTu.Count; i++)
                                {
                                    var da = gocList.FirstOrDefault(x => x.ThuTuMacDinh == thuTu[i]);
                                    char kyTu = (char)('A' + i);
                                    sb.Append($"<td style='width:25%'><b>{kyTu}.</b> {EncodeHtml(da?.NoiDungDapAn)}</td>");
                                }
                                sb.Append("</tr></table>");
                            }
                        }
                    }

                    var phanTl = maDe.ChiTietDeThis.Where(c => c.PhanThi == "TuLuan").OrderBy(c => c.ThuTuCauHoi).ToList();
                    if (phanTl.Any())
                    {
                        sb.Append("<h4>PHẦN II: TỰ LUẬN</h4>");
                        foreach (var ct in phanTl)
                        {
                            sb.Append($"<p><b>Câu {ct.ThuTuCauHoi} ({ct.DiemCauHoi:0.##}đ):</b> {EncodeHtml(ct.CauHoi?.NoiDung)}</p>");
                            int soDong = mapTl.ContainsKey(ct.CauHoiId) ? mapTl[ct.CauHoiId].SoDongGoiY : 6;
                            for (int d = 0; d < soDong; d++)
                                sb.Append("<p style='border-bottom: 1px dotted #888; height: 18px;'></p>");
                        }
                    }

                    sb.Append("</body></html>");
                    var entry = archive.CreateEntry($"MaDe_{maDe.MaDe}.doc");
                    using var writer = new StreamWriter(entry.Open(), Encoding.UTF8);
                    await writer.WriteAsync(sb.ToString());
                }

                var sbAns = new StringBuilder();
                sbAns.Append("<html><head><meta charset='utf-8'></head><body style='font-family: Times New Roman; font-size: 13pt;'>");
                sbAns.Append($"<h3 style='text-align:center'>ĐÁP ÁN VÀ HƯỚNG DẪN CHẤM - {EncodeHtml(deGoc.TenDeThi.ToUpper())}</h3>");
                sbAns.Append("<h4>I. BẢNG ĐÁP ÁN TRẮC NGHIỆM THEO MÃ ĐỀ</h4>");
                sbAns.Append("<table border='1' cellpadding='5' cellspacing='0' style='border-collapse:collapse; width:100%; text-align:center;'><tr><th>Câu</th>");
                var dsMaDe = deGoc.MaDePhus.OrderBy(m => m.MaDe).ToList();
                foreach (var md in dsMaDe) sbAns.Append($"<th>Mã {EncodeHtml(md.MaDe)}</th>");
                sbAns.Append("</tr>");

                int soCauTn = deGoc.ChiTietDeThiGocs.Count(c => c.PhanThi == "TracNghiem");
                for (int c = 1; c <= soCauTn; c++)
                {
                    sbAns.Append($"<tr><td><b>Câu {c}</b></td>");
                    foreach (var md in dsMaDe)
                    {
                        var ans = md.ChiTietDeThis.FirstOrDefault(x => x.PhanThi == "TracNghiem" && x.ThuTuCauHoi == c)?.DapAnDungSauTron ?? "-";
                        sbAns.Append($"<td>{EncodeHtml(ans)}</td>");
                    }
                    sbAns.Append("</tr>");
                }
                sbAns.Append("</table>");

                var dsTl = deGoc.ChiTietDeThiGocs.Where(c => c.PhanThi == "TuLuan").OrderBy(c => c.ThuTuCauHoi).ToList();
                if (dsTl.Any())
                {
                    sbAns.Append("<h4>II. HƯỚNG DẪN CHẤM PHẦN TỰ LUẬN</h4>");
                    foreach (var ct in dsTl)
                    {
                        var hd = mapTl.ContainsKey(ct.CauHoiId) ? mapTl[ct.CauHoiId] : null;
                        sbAns.Append($"<p><b>Câu {ct.ThuTuCauHoi} ({ct.DiemCauHoi:0.##} điểm):</b> {EncodeHtml(ct.CauHoi?.NoiDung)}</p>");
                        sbAns.Append($"<p><i>Đáp án chuẩn:</i> {EncodeHtml(hd?.HuongDanCham)}</p>");
                        if (!string.IsNullOrEmpty(hd?.ThangDiemChiTiet))
                            sbAns.Append($"<p><i>Thang điểm chi tiết:</i> {EncodeHtml(hd.ThangDiemChiTiet)}</p>");
                    }
                }
                sbAns.Append("</body></html>");

                var ansEntry = archive.CreateEntry($"DapAn_HuongDanCham_{deGoc.MaDeGoc}.doc");
                using (var ansWriter = new StreamWriter(ansEntry.Open(), Encoding.UTF8))
                {
                    await ansWriter.WriteAsync(sbAns.ToString());
                }

                if (!string.IsNullOrWhiteSpace(matKhauFile))
                {
                    var secEntry = archive.CreateEntry("ThongTinBaoMat.txt");
                    using var secWriter = new StreamWriter(secEntry.Open(), Encoding.UTF8);
                    await secWriter.WriteAsync($"Mã đề gốc: {deGoc.MaDeGoc}\nMật khẩu niêm phong in sao: {matKhauFile}\nThời điểm xuất bản: {DateTime.Now:dd/MM/yyyy HH:mm:ss}");
                }
            }

            await _deThiDAL.CapNhatXuatBanDeGocAsync(deThiGocId, matKhauFile);
            return memoryStream.ToArray();
        }

        public async Task<List<BaoCaoKhaoThiDto>> ThongKeKhaoThiAsync()
            => await _deThiDAL.ThongKeKhaoThiAsync();
    }
}
