using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DAL;
using DTO;

namespace BUS
{
    public interface IDanhMucBUS
    {
        Task<List<MonHoc>> LayDanhSachMonHocAsync();
        Task<MonHoc?> LayMonHocTheoIdAsync(int id);
        Task<int> ThemMonHocAsync(MonHoc m);
        Task<List<Chuong>> LayDanhSachChuongTheoMonAsync(int monHocId);
        Task<Chuong?> LayChuongTheoIdAsync(int id);
        Task<int> ThemChuongAsync(Chuong c);
        Task<List<int>> LayMonHocIdsDuocPhanCongAsync(int userId);
        Task<List<PhanCongMonHoc>> LayDanhSachPhanCongAsync();
        Task<bool> PhanCongGiangDayAsync(int nguoiDungId, int monHocId, string vaiTroMonHoc);
        Task<List<CauHinhHeThong>> LayDanhSachCauHinhAsync();
        Task<CauHinhHeThong?> LayCauHinhTheoMaAsync(string maThamSo);
        Task<bool> CapNhatCauHinhAsync(string maThamSo, string giaTri);
        Task<List<int>> LayMonHocQuanLyBoMonAsync(NguoiDung user);
        Task<List<int>> LayMonHocDuocSoanThaoAsync(NguoiDung user);
        Task<int> DonPhanCongKhacBoMonAsync(int nguoiDungId, int? khoaBoMonIdMoi, string? tenBoMonMoi);
    }

    public class DanhMucBUS : IDanhMucBUS
    {
        private readonly DanhMucDAL _danhMucDAL;

        public DanhMucBUS(DanhMucDAL danhMucDAL)
        {
            _danhMucDAL = danhMucDAL;
        }

        public async Task<List<MonHoc>> LayDanhSachMonHocAsync()
            => await _danhMucDAL.LayDanhSachMonHocAsync();

        public async Task<MonHoc?> LayMonHocTheoIdAsync(int id)
            => await _danhMucDAL.LayMonHocTheoIdAsync(id);

        public async Task<int> ThemMonHocAsync(MonHoc m)
            => await _danhMucDAL.ThemMonHocAsync(m);

        public async Task<List<Chuong>> LayDanhSachChuongTheoMonAsync(int monHocId)
            => await _danhMucDAL.LayDanhSachChuongTheoMonAsync(monHocId);

        public async Task<Chuong?> LayChuongTheoIdAsync(int id)
            => await _danhMucDAL.LayChuongTheoIdAsync(id);

        public async Task<int> ThemChuongAsync(Chuong c)
            => await _danhMucDAL.ThemChuongAsync(c);

        public async Task<List<int>> LayMonHocIdsDuocPhanCongAsync(int userId)
            => await _danhMucDAL.LayMonHocIdsDuocPhanCongAsync(userId);

        public async Task<List<PhanCongMonHoc>> LayDanhSachPhanCongAsync()
            => await _danhMucDAL.LayDanhSachPhanCongAsync();

        public async Task<bool> PhanCongGiangDayAsync(int nguoiDungId, int monHocId, string vaiTroMonHoc)
            => await _danhMucDAL.PhanCongGiangDayAsync(nguoiDungId, monHocId, vaiTroMonHoc);

        public async Task<List<CauHinhHeThong>> LayDanhSachCauHinhAsync()
            => await _danhMucDAL.LayDanhSachCauHinhAsync();

        public async Task<CauHinhHeThong?> LayCauHinhTheoMaAsync(string maThamSo)
            => await _danhMucDAL.LayCauHinhTheoMaAsync(maThamSo);

        public async Task<bool> CapNhatCauHinhAsync(string maThamSo, string giaTri)
            => await _danhMucDAL.CapNhatCauHinhAsync(maThamSo, giaTri);

        private static bool ThuocBoMonHienTai(MonHoc m, int? boMonId, string? tenBoMon)
        {
            if (boMonId.HasValue)
            {
                if (m.KhoaBoMonId.HasValue)
                    return m.KhoaBoMonId.Value == boMonId.Value;

                return !string.IsNullOrEmpty(tenBoMon) && m.BoMonQuanLy == tenBoMon;
            }

            return !string.IsNullOrEmpty(tenBoMon) && m.BoMonQuanLy == tenBoMon;
        }

        public async Task<List<int>> LayMonHocQuanLyBoMonAsync(NguoiDung user)
        {
            if (user == null) return new List<int>();
            string? tenBoMon = user.KhoaBoMon?.TenBoMon ?? user.BoMon;
            if (!user.KhoaBoMonId.HasValue && string.IsNullOrEmpty(tenBoMon))
                return new List<int>();

            var tatCaMon = await _danhMucDAL.LayDanhSachMonHocAsync();
            return tatCaMon
                .Where(m => ThuocBoMonHienTai(m, user.KhoaBoMonId, tenBoMon))
                .Select(m => m.Id)
                .Distinct()
                .ToList();
        }

        public async Task<List<int>> LayMonHocDuocSoanThaoAsync(NguoiDung user)
        {
            if (user == null) return new List<int>();

            string? khoaCuaUser = user.KhoaBoMon?.KhoaTrucThuoc;
            int? boMonIdCuaUser = user.KhoaBoMonId;
            string? tenBoMonCuaUser = user.KhoaBoMon?.TenBoMon ?? user.BoMon;

            if (!boMonIdCuaUser.HasValue && string.IsNullOrEmpty(khoaCuaUser) && string.IsNullOrEmpty(tenBoMonCuaUser))
            {
                return await _danhMucDAL.LayMonHocIdsDuocPhanCongAsync(user.Id);
            }

            var tatCaMon = await _danhMucDAL.LayDanhSachMonHocAsync();
            var monCuaBoMonIds = tatCaMon
                .Where(m => ThuocBoMonHienTai(m, boMonIdCuaUser, tenBoMonCuaUser))
                .Select(m => m.Id);

            var monDuocPhanCongIds = await _danhMucDAL.LayMonHocIdsDuocPhanCongAsync(user.Id);
            var monPhanCongCungKhoaIds = tatCaMon
                .Where(m => monDuocPhanCongIds.Contains(m.Id)
                         && (ThuocBoMonHienTai(m, boMonIdCuaUser, tenBoMonCuaUser)
                             || (!string.IsNullOrEmpty(khoaCuaUser) && m.KhoaBoMon != null && m.KhoaBoMon.KhoaTrucThuoc == khoaCuaUser)))
                .Select(m => m.Id);

            return monCuaBoMonIds
                .Union(monPhanCongCungKhoaIds)
                .Distinct()
                .ToList();
        }

        public async Task<int> DonPhanCongKhacBoMonAsync(int nguoiDungId, int? khoaBoMonIdMoi, string? tenBoMonMoi)
            => await _danhMucDAL.DonPhanCongKhacBoMonAsync(nguoiDungId, khoaBoMonIdMoi, tenBoMonMoi);
    }
}
