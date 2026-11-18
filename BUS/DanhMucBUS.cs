using System.Collections.Generic;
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
    }
}
