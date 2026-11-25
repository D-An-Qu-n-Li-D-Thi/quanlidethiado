using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DAL;
using DTO;

namespace BUS
{
    public interface IMaTranBUS
    {
        Task<List<MaTranDe>> LayDanhSachMaTranAsync(int? monHocId = null, string? trangThai = null);
        Task<MaTranDe?> LayChiTietMaTranAsync(int id);
        Task<List<int>> LayMonHocIdsDaTaoMaTranAsync(int userId);
        Task<(bool ThanhCong, string ThongBao)> TaoMaTranAsync(MaTranDe maTran, List<ChiTietMaTran> chiTiets);
        Task<(bool ThanhCong, string ThongBao)> GuiDuyetMaTranAsync(int id, int nguoiGuiId);
        Task<(bool ThanhCong, string ThongBao)> ThamDinhMaTranAsync(int id, bool chapNhan, int nguoiDuyetId, string? ghiChu);
        Task<List<ThongKeGiangVienDto>> ThongKeTienDoGiangVienAsync(List<int> monIdsDuocPhanCong, int? monHocId = null);
    }

    public class MaTranBUS : IMaTranBUS
    {
        private readonly MaTranDAL _maTranDAL;
        private readonly CauHoiDAL _cauHoiDAL;

        public MaTranBUS(MaTranDAL maTranDAL, CauHoiDAL cauHoiDAL)
        {
            _maTranDAL = maTranDAL;
            _cauHoiDAL = cauHoiDAL;
        }

        public async Task<List<MaTranDe>> LayDanhSachMaTranAsync(int? monHocId = null, string? trangThai = null)
            => await _maTranDAL.LayDanhSachMaTranAsync(monHocId, trangThai);

        public async Task<MaTranDe?> LayChiTietMaTranAsync(int id)
            => await _maTranDAL.LayChiTietMaTranAsync(id);

        public async Task<List<int>> LayMonHocIdsDaTaoMaTranAsync(int userId)
            => await _maTranDAL.LayMonHocIdsDaTaoMaTranCuaNguoiDungAsync(userId);

        public async Task<(bool ThanhCong, string ThongBao)> TaoMaTranAsync(MaTranDe maTran, List<ChiTietMaTran> chiTiets)
        {
            if (string.IsNullOrWhiteSpace(maTran.TenMaTran))
                return (false, "Tên ma trận đề không được để trống.");

            if (maTran.ThoiGianLamBai <= 0)
                return (false, "Thời gian làm bài phải lớn hơn 0 phút.");

            if (chiTiets == null || !chiTiets.Any())
                return (false, "Ma trận đề phải có ít nhất một tiêu chí phân bổ câu hỏi.");

            if (chiTiets.Any(c => c.SoLuongCau <= 0 || c.DiemMoiCau <= 0))
                return (false, "Mỗi tiêu chí trong ma trận phải có số lượng câu và điểm mỗi câu lớn hơn 0.");

            int tongCau = chiTiets.Sum(c => c.SoLuongCau);
            decimal tongDiem = chiTiets.Sum(c => c.SoLuongCau * c.DiemMoiCau);

            if (tongCau <= 0) return (false, "Tổng số câu hỏi của ma trận phải lớn hơn 0.");
            if (tongDiem != 10.00m) return (false, $"Tổng điểm của toàn bộ đề thi phải đúng 10.00 điểm. Hiện tại tổng là {tongDiem:0.##} điểm.");

            maTran.TongSoCau = tongCau;
            maTran.TongDiem = 10.00m;
            maTran.TongDiemTracNghiem = chiTiets.Where(c => c.LoaiCauHoi == "TracNghiem").Sum(c => c.SoLuongCau * c.DiemMoiCau);
            maTran.TongDiemTuLuan = chiTiets.Where(c => c.LoaiCauHoi == "TuLuan").Sum(c => c.SoLuongCau * c.DiemMoiCau);
            maTran.TrangThai = "Nhap";
            maTran.NgayTao = DateTime.Now;

            await _maTranDAL.TaoMaTranAsync(maTran, chiTiets);
            return (true, "Tạo ma trận đề thi thành công! Đang ở trạng thái Nháp.");
        }

        public async Task<(bool ThanhCong, string ThongBao)> GuiDuyetMaTranAsync(int id, int nguoiGuiId)
        {
            var mt = await _maTranDAL.LayChiTietMaTranAsync(id);
            if (mt == null) return (false, "Không tìm thấy ma trận đề thi.");
            if (mt.NguoiTaoId != nguoiGuiId) return (false, "Bạn chỉ được gửi duyệt ma trận do mình lập.");
            if (mt.TrangThai != "Nhap" && mt.TrangThai != "TuChoi") return (false, "Trạng thái ma trận không hợp lệ để gửi duyệt.");

            await _maTranDAL.CapNhatTrangThaiMaTranAsync(id, "ChoDuyet");
            return (true, "Đã gửi ma trận đề thi lên Trưởng bộ môn thẩm định.");
        }

        public async Task<(bool ThanhCong, string ThongBao)> ThamDinhMaTranAsync(int id, bool chapNhan, int nguoiDuyetId, string? ghiChu)
        {
            var mt = await _maTranDAL.LayChiTietMaTranAsync(id);
            if (mt == null) return (false, "Không tìm thấy ma trận.");
            if (mt.NguoiTaoId == nguoiDuyetId)
                return (false, "Bạn không thể tự thẩm định ma trận đề do chính mình lập để đảm bảo tính khách quan.");
            if (mt.TrangThai != "ChoDuyet") return (false, "Ma trận không ở trạng thái Chờ duyệt.");
            if (!chapNhan && string.IsNullOrWhiteSpace(ghiChu)) return (false, "Vui lòng nhập lý do từ chối ma trận.");

            if (chapNhan)
            {
                // Kiểm tra ngân hàng câu hỏi đã duyệt có đủ số lượng cho từng tiêu chí của ma trận hay không
                var thongKeDaDuyet = await _cauHoiDAL.LayThongKeSoLuongCauHoiDaDuyetAsync(mt.MonHocId);
                var yeuCauTheoNhom = mt.ChiTietMaTrans
                    .GroupBy(c => new { c.ChuongId, c.LoaiCauHoi, c.MucDo })
                    .Select(g => new
                    {
                        g.Key.ChuongId,
                        g.Key.LoaiCauHoi,
                        g.Key.MucDo,
                        TenChuong = g.First().Chuong?.TenChuong ?? $"Chương #{g.Key.ChuongId}",
                        SoCauCan = g.Sum(x => x.SoLuongCau)
                    });

                foreach (var yc in yeuCauTheoNhom)
                {
                    string key = $"{yc.ChuongId}_{yc.LoaiCauHoi}_{yc.MucDo}";
                    int hienCo = thongKeDaDuyet.TryGetValue(key, out var val) ? val : 0;
                    if (hienCo < yc.SoCauCan)
                    {
                        string loaiLabel = yc.LoaiCauHoi == "TracNghiem" ? "Trắc nghiệm" : "Tự luận";
                        return (false, $"Ngân hàng câu hỏi đã duyệt chưa đủ để phê duyệt ma trận tại '{yc.TenChuong}' ({loaiLabel} - {yc.MucDo}): cần {yc.SoCauCan} câu, hiện mới duyệt {hienCo} câu.");
                    }
                }
            }

            string newStatus = chapNhan ? "DaDuyet" : "TuChoi";
            await _maTranDAL.CapNhatTrangThaiMaTranAsync(id, newStatus);
            await _cauHoiDAL.ThemLichSuDuyetAsync(new LichSuKiemDuyet
            {
                LoaiDoiTuong = "MaTran",
                DoiTuongId = mt.Id,
                KetQua = chapNhan ? "Dat" : "KhongDat",
                GhiChu = ghiChu,
                ThoiGian = DateTime.Now,
                NguoiDuyetId = nguoiDuyetId
            });

            return (true, chapNhan ? "Đã phê duyệt ma trận đề thi." : "Đã từ chối ma trận và gửi góp ý.");
        }

        public async Task<List<ThongKeGiangVienDto>> ThongKeTienDoGiangVienAsync(List<int> monIdsDuocPhanCong, int? monHocId = null)
            => await _maTranDAL.ThongKeTienDoGiangVienAsync(monIdsDuocPhanCong, monHocId);
    }
}
