using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DAL;
using DTO;

namespace BUS
{
    public interface ICauHoiBUS
    {
        Task<List<CauHoiTracNghiem>> LayDanhSachTracNghiemAsync(int? monHocId = null, int? chuongId = null);
        Task<List<CauHoiTuLuan>> LayDanhSachTuLuanAsync(int? monHocId = null, int? chuongId = null);
        Task<CauHoi?> LayTheoIdAsync(int id);
        Task<List<LichSuKiemDuyet>> LayLichSuDuyetAsync(int cauHoiId);
        Task<List<LichSuKiemDuyet>> LayLichSuDuyetAsync(string loaiDoiTuong, int doiTuongId);
        Task<Dictionary<int, string>> LayMapGopYTuChoiAsync(string loaiDoiTuong, List<int> doiTuongIds);
        Task<List<int>> LayMonHocIdsDaSoanAsync(int userId);
        Task<HashSet<int>> LayCauHoiIdsDaSuDungAsync(List<int> cauHoiIds);
        Task<(bool ThanhCong, string ThongBao)> ThemMoiCauHoiAsync(CauHoi cauHoi);
        Task<(bool ThanhCong, string ThongBao)> CapNhatTracNghiemAsync(int id, int nguoiSuaId, int chuongId, string mucDo, string noiDung, List<string> dsDapAn, int dapAnDung);
        Task<(bool ThanhCong, string ThongBao)> CapNhatTuLuanAsync(int id, int nguoiSuaId, int chuongId, string mucDo, string noiDung, string huongDanCham, string? thangDiem, decimal diemMacDinh, int soDong);
        Task<(bool ThanhCong, string ThongBao)> XoaCauHoiAsync(int id, int nguoiXoaId);
        Task<(bool ThanhCong, string ThongBao)> GuiDuyetCauHoiAsync(int cauHoiId);
        Task<(bool ThanhCong, string ThongBao)> ThamDinhCauHoiAsync(int cauHoiId, bool chapNhan, int nguoiDuyetId, string? ghiChu);
        Task<(bool ThanhCong, string ThongBao)> YeuCauMoKhoaAsync(int cauHoiId, int nguoiTaoId, string lyDo);
        Task<(bool ThanhCong, string ThongBao)> XuLyMoKhoaAsync(int cauHoiId, bool dongY, int nguoiDuyetId);
        Task<(int ThanhCong, List<string> DanhSachLoi)> ImportTuCsvAsync(Stream fileStream, int chuongId, int nguoiTaoId);
        Task<byte[]> ExportRaCsvAsync(int? monHocId, string? loaiCauHoi);
        Task<Dictionary<string, int>> LayThongKeSoLuongCauHoiDaDuyetAsync(int monHocId);
    }

    public class CauHoiBUS : ICauHoiBUS
    {
        private readonly CauHoiDAL _cauHoiDAL;

        public CauHoiBUS(CauHoiDAL cauHoiDAL)
        {
            _cauHoiDAL = cauHoiDAL;
        }

        public async Task<List<CauHoiTracNghiem>> LayDanhSachTracNghiemAsync(int? monHocId = null, int? chuongId = null)
            => await _cauHoiDAL.LayDanhSachTracNghiemAsync(monHocId, chuongId);

        public async Task<List<CauHoiTuLuan>> LayDanhSachTuLuanAsync(int? monHocId = null, int? chuongId = null)
            => await _cauHoiDAL.LayDanhSachTuLuanAsync(monHocId, chuongId);

        public async Task<CauHoi?> LayTheoIdAsync(int id)
            => await _cauHoiDAL.LayTheoIdAsync(id);

        public async Task<List<LichSuKiemDuyet>> LayLichSuDuyetAsync(int cauHoiId)
            => await _cauHoiDAL.LayLichSuDuyetAsync("CauHoi", cauHoiId);

        public async Task<List<LichSuKiemDuyet>> LayLichSuDuyetAsync(string loaiDoiTuong, int doiTuongId)
            => await _cauHoiDAL.LayLichSuDuyetAsync(loaiDoiTuong, doiTuongId);

        public async Task<Dictionary<int, string>> LayMapGopYTuChoiAsync(string loaiDoiTuong, List<int> doiTuongIds)
            => await _cauHoiDAL.LayLichSuTuChoiMoiNhatMapAsync(loaiDoiTuong, doiTuongIds);

        public async Task<List<int>> LayMonHocIdsDaSoanAsync(int userId)
            => await _cauHoiDAL.LayMonHocIdsDaSoanCuaNguoiDungAsync(userId);

        public async Task<HashSet<int>> LayCauHoiIdsDaSuDungAsync(List<int> cauHoiIds)
            => await _cauHoiDAL.LayCauHoiIdsDaSuDungAsync(cauHoiIds);

        public async Task<(bool ThanhCong, string ThongBao)> ThemMoiCauHoiAsync(CauHoi cauHoi)
        {
            var (hopLe, loi) = cauHoi.KiemTraHopLe();
            if (!hopLe) return (false, loi);

            if (cauHoi is CauHoiTracNghiem tn)
            {
                await _cauHoiDAL.ThemTracNghiemAsync(tn, tn.DapAnTracNghiems.ToList());
                return (true, "Thêm mới câu hỏi trắc nghiệm thành công!");
            }
            else if (cauHoi is CauHoiTuLuan tl)
            {
                if (tl.DapAnTuLuan == null) return (false, "Chưa có đáp án tự luận.");
                await _cauHoiDAL.ThemTuLuanAsync(tl, tl.DapAnTuLuan);
                return (true, "Thêm mới câu hỏi tự luận thành công!");
            }

            return (false, "Loại câu hỏi không hỗ trợ.");
        }

        public async Task<(bool ThanhCong, string ThongBao)> CapNhatTracNghiemAsync(int id, int nguoiSuaId, int chuongId, string mucDo, string noiDung, List<string> dsDapAn, int dapAnDung)
        {
            var cauHoi = await _cauHoiDAL.LayTheoIdAsync(id) as CauHoiTracNghiem;
            if (cauHoi == null) return (false, "Không tìm thấy câu hỏi.");
            if (cauHoi.NguoiTaoId != nguoiSuaId) return (false, "Bạn chỉ có quyền sửa câu hỏi do chính mình soạn thảo.");
            if (!cauHoi.CoTheChinhSua()) return (false, "Câu hỏi đã duyệt hoặc đang chờ duyệt, không thể chỉnh sửa trực tiếp. Vui lòng gửi yêu cầu mở khóa.");
            if (await _cauHoiDAL.KiemTraCauHoiDaSuDungAsync(id))
                return (false, "Câu hỏi đã được sử dụng trong đề thi, không thể chỉnh sửa nội dung hoặc đáp án.");

            cauHoi.ChuongId = chuongId;
            cauHoi.MucDo = mucDo;
            cauHoi.NoiDung = noiDung;

            var listDapAn = new List<DapAnTracNghiem>();
            for (int i = 0; i < dsDapAn.Count; i++)
            {
                listDapAn.Add(new DapAnTracNghiem
                {
                    CauHoiId = id,
                    NoiDungDapAn = dsDapAn[i],
                    ThuTuMacDinh = i + 1,
                    LaDapAnDung = (i + 1) == dapAnDung
                });
            }
            cauHoi.DapAnTracNghiems = listDapAn;

            var (hopLe, loi) = cauHoi.KiemTraHopLe();
            if (!hopLe) return (false, loi);

            await _cauHoiDAL.CapNhatTracNghiemAsync(id, chuongId, mucDo, noiDung, listDapAn);
            return (true, "Cập nhật câu hỏi trắc nghiệm thành công!");
        }

        public async Task<(bool ThanhCong, string ThongBao)> CapNhatTuLuanAsync(int id, int nguoiSuaId, int chuongId, string mucDo, string noiDung, string huongDanCham, string? thangDiem, decimal diemMacDinh, int soDong)
        {
            var cauHoi = await _cauHoiDAL.LayTheoIdAsync(id) as CauHoiTuLuan;
            if (cauHoi == null) return (false, "Không tìm thấy câu hỏi.");
            if (cauHoi.NguoiTaoId != nguoiSuaId) return (false, "Bạn chỉ có quyền sửa câu hỏi do chính mình tạo.");
            if (!cauHoi.CoTheChinhSua()) return (false, "Câu hỏi đã duyệt hoặc đang chờ duyệt, không thể chỉnh sửa trực tiếp.");
            if (await _cauHoiDAL.KiemTraCauHoiDaSuDungAsync(id))
                return (false, "Câu hỏi đã được sử dụng trong đề thi, không thể chỉnh sửa nội dung hoặc đáp án.");

            cauHoi.ChuongId = chuongId;
            cauHoi.MucDo = mucDo;
            cauHoi.NoiDung = noiDung;
            cauHoi.DapAnTuLuan = new DapAnTuLuan
            {
                CauHoiId = id,
                HuongDanCham = huongDanCham,
                ThangDiemChiTiet = thangDiem,
                DiemMacDinh = diemMacDinh,
                SoDongGoiY = soDong
            };

            var (hopLe, loi) = cauHoi.KiemTraHopLe();
            if (!hopLe) return (false, loi);

            await _cauHoiDAL.CapNhatTuLuanAsync(id, chuongId, mucDo, noiDung, huongDanCham, thangDiem, diemMacDinh, soDong);
            return (true, "Cập nhật câu hỏi tự luận thành công!");
        }

        public async Task<(bool ThanhCong, string ThongBao)> XoaCauHoiAsync(int id, int nguoiXoaId)
        {
            var cauHoi = await _cauHoiDAL.LayTheoIdAsync(id);
            if (cauHoi == null) return (false, "Không tìm thấy câu hỏi.");
            if (cauHoi.NguoiTaoId != nguoiXoaId) return (false, "Bạn không thể xóa câu hỏi của giảng viên khác.");
            if (!cauHoi.CoTheChinhSua()) return (false, "Chỉ có thể xóa câu hỏi chưa gửi duyệt (trạng thái Bản nháp hoặc Cần sửa).");

            bool daDung = await _cauHoiDAL.KiemTraCauHoiDaSuDungAsync(id);
            if (daDung) return (false, "Câu hỏi đã được sử dụng trong đề thi, không thể xóa.");

            await _cauHoiDAL.XoaCauHoiAsync(id);
            return (true, "Đã xóa câu hỏi thành công.");
        }

        public async Task<(bool ThanhCong, string ThongBao)> GuiDuyetCauHoiAsync(int cauHoiId)
        {
            var cauHoi = await _cauHoiDAL.LayTheoIdAsync(cauHoiId);
            if (cauHoi == null) return (false, "Không tìm thấy câu hỏi.");

            try
            {
                cauHoi.GuiKiemDuyet();
                await _cauHoiDAL.CapNhatTrangThaiAsync(cauHoiId, cauHoi.TrangThai);
                return (true, "Đã gửi câu hỏi lên Trưởng bộ môn kiểm duyệt.");
            }
            catch (InvalidOperationException ex)
            {
                return (false, ex.Message);
            }
        }

        public async Task<(bool ThanhCong, string ThongBao)> ThamDinhCauHoiAsync(int cauHoiId, bool chapNhan, int nguoiDuyetId, string? ghiChu)
        {
            var cauHoi = await _cauHoiDAL.LayTheoIdAsync(cauHoiId);
            if (cauHoi == null) return (false, "Không tìm thấy câu hỏi.");
            if (cauHoi.NguoiTaoId == nguoiDuyetId)
                return (false, "Bạn không thể tự thẩm định câu hỏi do chính mình biên soạn để đảm bảo tính khách quan.");

            try
            {
                if (chapNhan) cauHoi.PheDuyet();
                else cauHoi.TuChoi();

                await _cauHoiDAL.CapNhatTrangThaiAsync(cauHoiId, cauHoi.TrangThai);
                await _cauHoiDAL.ThemLichSuDuyetAsync(new LichSuKiemDuyet
                {
                    LoaiDoiTuong = "CauHoi",
                    DoiTuongId = cauHoi.Id,
                    KetQua = chapNhan ? "Dat" : "KhongDat",
                    GhiChu = ghiChu,
                    ThoiGian = DateTime.Now,
                    NguoiDuyetId = nguoiDuyetId
                });

                return (true, chapNhan ? "Đã duyệt câu hỏi vào ngân hàng chính thức." : "Đã từ chối câu hỏi và gửi phản hồi cho Giảng viên.");
            }
            catch (InvalidOperationException ex)
            {
                return (false, ex.Message);
            }
        }

        public async Task<(bool ThanhCong, string ThongBao)> YeuCauMoKhoaAsync(int cauHoiId, int nguoiTaoId, string lyDo)
        {
            var cauHoi = await _cauHoiDAL.LayTheoIdAsync(cauHoiId);
            if (cauHoi == null) return (false, "Không tìm thấy câu hỏi.");
            if (cauHoi.NguoiTaoId != nguoiTaoId) return (false, "Bạn chỉ có thể xin mở khóa câu hỏi của chính mình.");
            if (await _cauHoiDAL.KiemTraCauHoiDaSuDungAsync(cauHoiId))
                return (false, "Câu hỏi đã được sử dụng trong đề thi, không thể mở khóa chỉnh sửa để đảm bảo tính toàn vẹn dữ liệu.");

            try
            {
                cauHoi.YeuCauMoKhoa(lyDo);
                await _cauHoiDAL.CapNhatTrangThaiAsync(cauHoiId, cauHoi.TrangThai, cauHoi.LyDoMoKhoa);
                return (true, "Đã gửi yêu cầu mở khóa câu hỏi lên Trưởng bộ môn.");
            }
            catch (InvalidOperationException ex)
            {
                return (false, ex.Message);
            }
        }

        public async Task<(bool ThanhCong, string ThongBao)> XuLyMoKhoaAsync(int cauHoiId, bool dongY, int nguoiDuyetId)
        {
            var cauHoi = await _cauHoiDAL.LayTheoIdAsync(cauHoiId);
            if (cauHoi == null) return (false, "Không tìm thấy câu hỏi.");
            if (cauHoi.NguoiTaoId == nguoiDuyetId)
                return (false, "Bạn không thể tự xử lý yêu cầu mở khóa câu hỏi do chính mình soạn.");
            if (dongY && await _cauHoiDAL.KiemTraCauHoiDaSuDungAsync(cauHoiId))
                return (false, "Câu hỏi đã được sử dụng trong đề thi, không thể mở khóa về trạng thái Nháp.");

            try
            {
                string lyDoCu = cauHoi.LyDoMoKhoa ?? "";
                cauHoi.XuLyMoKhoa(dongY);

                await _cauHoiDAL.CapNhatTrangThaiAsync(cauHoiId, cauHoi.TrangThai, cauHoi.LyDoMoKhoa);
                await _cauHoiDAL.ThemLichSuDuyetAsync(new LichSuKiemDuyet
                {
                    LoaiDoiTuong = "CauHoi",
                    DoiTuongId = cauHoi.Id,
                    KetQua = dongY ? "Dat" : "KhongDat",
                    GhiChu = dongY ? $"Đồng ý mở khóa sửa đổi ({lyDoCu})" : "Từ chối yêu cầu mở khóa",
                    ThoiGian = DateTime.Now,
                    NguoiDuyetId = nguoiDuyetId
                });

                return (true, dongY ? "Đã mở khóa câu hỏi về trạng thái Nháp để Giảng viên chỉnh sửa." : "Đã từ chối yêu cầu mở khóa.");
            }
            catch (InvalidOperationException ex)
            {
                return (false, ex.Message);
            }
        }

        private static string CleanCsvValue(string? s)
        {
            if (string.IsNullOrWhiteSpace(s)) return string.Empty;
            var trimmed = s.Trim();
            while ((trimmed.StartsWith('"') && trimmed.EndsWith('"')) || (trimmed.StartsWith('\'') && trimmed.EndsWith('\'')))
            {
                if (trimmed.Length >= 2)
                    trimmed = trimmed.Substring(1, trimmed.Length - 2).Trim();
                else
                    break;
            }
            trimmed = trimmed.Trim('"', '\'', '“', '”', '‘', '’');
            return trimmed.Replace("\"\"", "\"").Trim();
        }

        private static List<string> SplitCsvLine(string line)
        {
            var result = new List<string>();
            if (string.IsNullOrWhiteSpace(line)) return result;

            string trimmed = line.Trim();
            if (trimmed.StartsWith('"') && trimmed.EndsWith('"') && trimmed.Length >= 2)
            {
                string inner = trimmed.Substring(1, trimmed.Length - 2);
                if (!inner.Contains('"') && (inner.Contains(';') || inner.Contains('\t') || inner.Contains(',')))
                {
                    trimmed = inner;
                }
            }

            char delimiter = ';';
            if (trimmed.Contains(';')) delimiter = ';';
            else if (trimmed.Contains('\t')) delimiter = '\t';
            else if (trimmed.Contains(',')) delimiter = ',';

            var cur = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < trimmed.Length; i++)
            {
                char c = trimmed[i];
                if (c == '"' || c == '“' || c == '”')
                {
                    inQuotes = !inQuotes;
                }
                else if (c == delimiter && !inQuotes)
                {
                    result.Add(CleanCsvValue(cur.ToString()));
                    cur.Clear();
                    continue;
                }
                cur.Append(c);
            }
            result.Add(CleanCsvValue(cur.ToString()));
            return result;
        }

        public async Task<(int ThanhCong, List<string> DanhSachLoi)> ImportTuCsvAsync(Stream fileStream, int chuongId, int nguoiTaoId)
        {
            var loiList = new List<string>();
            int thanhCong = 0;

            using var reader = new StreamReader(fileStream, Encoding.UTF8);
            int lineNum = 0;
            string? line;
            while ((line = await reader.ReadLineAsync()) != null)
            {
                lineNum++;
                if (lineNum == 1 || string.IsNullOrWhiteSpace(line)) continue;

                var cols = SplitCsvLine(line);
                if (cols.Count < 3)
                {
                    loiList.Add($"Dòng {lineNum}: Thiếu cột dữ liệu chuẩn.");
                    continue;
                }

                string loai = cols[0].Trim();
                string mucDo = cols[1].Trim();
                string noiDung = cols[2].Trim();

                if (string.IsNullOrWhiteSpace(noiDung))
                {
                    loiList.Add($"Dòng {lineNum}: Nội dung câu hỏi trống.");
                    continue;
                }

                if (loai.Equals("TracNghiem", StringComparison.OrdinalIgnoreCase) || loai.Equals("TN", StringComparison.OrdinalIgnoreCase))
                {
                    if (cols.Count < 8)
                    {
                        loiList.Add($"Dòng {lineNum}: Câu trắc nghiệm phải đủ 4 phương án và đáp án đúng.");
                        continue;
                    }
                    string daDungRaw = cols[7]?.Trim() ?? "";
                    int dapAnDung = 0;
                    if (!int.TryParse(daDungRaw, out dapAnDung))
                    {
                        if (daDungRaw.Equals("A", StringComparison.OrdinalIgnoreCase)) dapAnDung = 1;
                        else if (daDungRaw.Equals("B", StringComparison.OrdinalIgnoreCase)) dapAnDung = 2;
                        else if (daDungRaw.Equals("C", StringComparison.OrdinalIgnoreCase)) dapAnDung = 3;
                        else if (daDungRaw.Equals("D", StringComparison.OrdinalIgnoreCase)) dapAnDung = 4;
                    }

                    if (dapAnDung < 1 || dapAnDung > 4)
                    {
                        loiList.Add($"Dòng {lineNum}: Đáp án đúng phải là 1, 2, 3, 4 hoặc A, B, C, D.");
                        continue;
                    }

                    var tn = new CauHoiTracNghiem
                    {
                        ChuongId = chuongId,
                        MucDo = mucDo,
                        NoiDung = noiDung,
                        NguoiTaoId = nguoiTaoId,
                        DapAnTracNghiems = new List<DapAnTracNghiem>
                        {
                            new() { NoiDungDapAn = cols[3], ThuTuMacDinh = 1, LaDapAnDung = dapAnDung == 1 },
                            new() { NoiDungDapAn = cols[4], ThuTuMacDinh = 2, LaDapAnDung = dapAnDung == 2 },
                            new() { NoiDungDapAn = cols[5], ThuTuMacDinh = 3, LaDapAnDung = dapAnDung == 3 },
                            new() { NoiDungDapAn = cols[6], ThuTuMacDinh = 4, LaDapAnDung = dapAnDung == 4 }
                        }
                    };
                    var (ok, err) = tn.KiemTraHopLe();
                    if (!ok) { loiList.Add($"Dòng {lineNum}: {err}"); continue; }
                    
                    await _cauHoiDAL.ThemTracNghiemAsync(tn, tn.DapAnTracNghiems.ToList());
                    thanhCong++;
                }
                else if (loai.Equals("TuLuan", StringComparison.OrdinalIgnoreCase) || loai.Equals("TL", StringComparison.OrdinalIgnoreCase))
                {
                    string huongDan = cols.Count > 8 ? cols[8] : string.Empty;
                    string thangDiem = cols.Count > 9 ? cols[9] : string.Empty;
                    string diemRaw = cols.Count > 10 ? cols[10].Replace(',', '.') : "2.0";
                    decimal diem = decimal.TryParse(diemRaw, NumberStyles.Any, CultureInfo.InvariantCulture, out var d) ? d : 2.0m;
                    int soDong = (cols.Count > 11 && int.TryParse(cols[11], out var sd)) ? sd : 8;

                    var tl = new CauHoiTuLuan
                    {
                        ChuongId = chuongId,
                        MucDo = mucDo,
                        NoiDung = noiDung,
                        NguoiTaoId = nguoiTaoId,
                        DapAnTuLuan = new DapAnTuLuan
                        {
                            HuongDanCham = huongDan,
                            ThangDiemChiTiet = thangDiem,
                            DiemMacDinh = diem,
                            SoDongGoiY = soDong
                        }
                    };
                    var (ok, err) = tl.KiemTraHopLe();
                    if (!ok) { loiList.Add($"Dòng {lineNum}: {err}"); continue; }
                    
                    await _cauHoiDAL.ThemTuLuanAsync(tl, tl.DapAnTuLuan);
                    thanhCong++;
                }
                else
                {
                    loiList.Add($"Dòng {lineNum}: Loại câu hỏi '{loai}' không hợp lệ (chỉ nhận TracNghiem hoặc TuLuan).");
                }
            }

            return (thanhCong, loiList);
        }

        public async Task<byte[]> ExportRaCsvAsync(int? monHocId, string? loaiCauHoi)
        {
            var sb = new StringBuilder();
            sb.AppendLine("LoaiCauHoi;MucDo;NoiDung;DapAnA;DapAnB;DapAnC;DapAnD;DapAnDung;HuongDanCham;ThangDiemChiTiet;DiemMacDinh;SoDongGoiY");

            if (string.IsNullOrEmpty(loaiCauHoi) || loaiCauHoi == "TracNghiem")
            {
                var listTn = await LayDanhSachTracNghiemAsync(monHocId);
                foreach (var q in listTn)
                {
                    var da = q.DapAnTracNghiems.OrderBy(x => x.ThuTuMacDinh).ToList();
                    int dung = da.FirstOrDefault(x => x.LaDapAnDung)?.ThuTuMacDinh ?? 1;
                    string a = da.ElementAtOrDefault(0)?.NoiDungDapAn.Replace(";", ",") ?? "";
                    string b = da.ElementAtOrDefault(1)?.NoiDungDapAn.Replace(";", ",") ?? "";
                    string c = da.ElementAtOrDefault(2)?.NoiDungDapAn.Replace(";", ",") ?? "";
                    string d = da.ElementAtOrDefault(3)?.NoiDungDapAn.Replace(";", ",") ?? "";
                    sb.AppendLine($"TracNghiem;{q.MucDo};{q.NoiDung.Replace(";", ",")};{a};{b};{c};{d};{dung};;;;");
                }
            }

            if (string.IsNullOrEmpty(loaiCauHoi) || loaiCauHoi == "TuLuan")
            {
                var listTl = await LayDanhSachTuLuanAsync(monHocId);
                foreach (var q in listTl)
                {
                    var tl = q.DapAnTuLuan;
                    string hd = tl?.HuongDanCham.Replace(";", ",").Replace("\n", " ") ?? "";
                    string td = tl?.ThangDiemChiTiet?.Replace(";", ",").Replace("\n", " ") ?? "";
                    string diemStr = (tl?.DiemMacDinh ?? 2.0m).ToString("0.##", CultureInfo.InvariantCulture);
                    sb.AppendLine($"TuLuan;{q.MucDo};{q.NoiDung.Replace(";", ",")};;;;;;{hd};{td};{diemStr};{tl?.SoDongGoiY ?? 8}");
                }
            }

            return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        }

        public async Task<Dictionary<string, int>> LayThongKeSoLuongCauHoiDaDuyetAsync(int monHocId)
            => await _cauHoiDAL.LayThongKeSoLuongCauHoiDaDuyetAsync(monHocId);
    }
}


