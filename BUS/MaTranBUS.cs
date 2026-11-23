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

        public async Task<(bool ThanhCong, string ThongBao)> TaoMaTranAsync(MaTranDe maTran, List<ChiTietMaTran> chiTiets)
        {
            if (string.IsNullOrWhiteSpace(maTran.TenMaTran))
                return (false, "TÃªn ma tráº­n Ä‘á» khÃ´ng Ä‘Æ°á»£c Ä‘á»ƒ trá»‘ng.");

            if (chiTiets == null || !chiTiets.Any())
                return (false, "Ma tráº­n Ä‘á» pháº£i cÃ³ Ã­t nháº¥t má»™t tiÃªu chÃ­ phÃ¢n bá»• cÃ¢u há»i.");

            int tongCau = chiTiets.Sum(c => c.SoLuongCau);
            decimal tongDiem = chiTiets.Sum(c => c.SoLuongCau * c.DiemMoiCau);

            if (tongCau <= 0) return (false, "Tá»•ng sá»‘ cÃ¢u há»i cá»§a ma tráº­n pháº£i lá»›n hÆ¡n 0.");
            if (tongDiem != 10.00m) return (false, $"Tá»•ng Ä‘iá»ƒm cá»§a toÃ n bá»™ Ä‘á» thi pháº£i Ä‘Ãºng 10.00 Ä‘iá»ƒm. Hiá»‡n táº¡i tá»•ng lÃ  {tongDiem:0.##} Ä‘iá»ƒm.");

            maTran.TongSoCau = tongCau;
            maTran.TongDiem = 10.00m;
            maTran.TongDiemTracNghiem = chiTiets.Where(c => c.LoaiCauHoi == "TracNghiem").Sum(c => c.SoLuongCau * c.DiemMoiCau);
            maTran.TongDiemTuLuan = chiTiets.Where(c => c.LoaiCauHoi == "TuLuan").Sum(c => c.SoLuongCau * c.DiemMoiCau);
            maTran.TrangThai = "Nhap";
            maTran.NgayTao = DateTime.Now;

            await _maTranDAL.TaoMaTranAsync(maTran, chiTiets);
            return (true, "Táº¡o ma tráº­n Ä‘á» thi thÃ nh cÃ´ng! Äang á»Ÿ tráº¡ng thÃ¡i NhÃ¡p.");
        }

        public async Task<(bool ThanhCong, string ThongBao)> GuiDuyetMaTranAsync(int id, int nguoiGuiId)
        {
            var mt = await _maTranDAL.LayChiTietMaTranAsync(id);
            if (mt == null) return (false, "KhÃ´ng tÃ¬m tháº¥y ma tráº­n Ä‘á» thi.");
            if (mt.NguoiTaoId != nguoiGuiId) return (false, "Báº¡n chá»‰ Ä‘Æ°á»£c gá»­i duyá»‡t ma tráº­n do mÃ¬nh láº­p.");
            if (mt.TrangThai != "Nhap" && mt.TrangThai != "TuChoi") return (false, "Tráº¡ng thÃ¡i ma tráº­n khÃ´ng há»£p lá»‡ Ä‘á»ƒ gá»­i duyá»‡t.");

            await _maTranDAL.CapNhatTrangThaiMaTranAsync(id, "ChoDuyet");
            return (true, "ÄÃ£ gá»­i ma tráº­n Ä‘á» thi lÃªn TrÆ°á»Ÿng bá»™ mÃ´n tháº©m Ä‘á»‹nh.");
        }

        public async Task<(bool ThanhCong, string ThongBao)> ThamDinhMaTranAsync(int id, bool chapNhan, int nguoiDuyetId, string? ghiChu)
        {
            var mt = await _maTranDAL.LayChiTietMaTranAsync(id);
            if (mt == null) return (false, "KhÃ´ng tÃ¬m tháº¥y ma tráº­n.");
            if (mt.TrangThai != "ChoDuyet") return (false, "Ma tráº­n khÃ´ng á»Ÿ tráº¡ng thÃ¡i Chá» duyá»‡t.");
            if (!chapNhan && string.IsNullOrWhiteSpace(ghiChu)) return (false, "Vui lÃ²ng nháº­p lÃ½ do tá»« chá»‘i ma tráº­n.");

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

            return (true, chapNhan ? "ÄÃ£ phÃª duyá»‡t ma tráº­n Ä‘á» thi." : "ÄÃ£ tá»« chá»‘i ma tráº­n vÃ  gá»­i gÃ³p Ã½.");
        }

        public async Task<List<ThongKeGiangVienDto>> ThongKeTienDoGiangVienAsync(List<int> monIdsDuocPhanCong, int? monHocId = null)
            => await _maTranDAL.ThongKeTienDoGiangVienAsync(monIdsDuocPhanCong, monHocId);
    }
}

