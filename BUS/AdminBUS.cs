using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using DAL;
using DTO;

namespace BUS
{
    public interface IAdminBUS
    {
        Task<List<NguoiDung>> LayDanhSachNguoiDungAsync();
        Task<(bool ThanhCong, string ThongBao)> CapNhatQuyenVaTrangThaiAsync(int userId, int vaiTroId, string trangThai, int? khoaBoMonId = null);
        Task<string> SinhMaNhanVienMoiAsync(string prefix, int excludeUserId = 0);
        Task<(bool ThanhCong, string ThongBao)> ThemKhoaBoMonAsync(KhoaBoMon kbm);
        Task<(bool ThanhCong, string ThongBao)> ThemMonHocAsync(MonHoc monHoc);
        Task<(bool ThanhCong, string ThongBao)> ThemChuongAsync(Chuong chuong);
        Task<(bool ThanhCong, string ThongBao)> PhanCongGiangDayAsync(int nguoiDungId, int monHocId, string vaiTroMonHoc);
        Task<List<CauHinhHeThong>> LayCauHinhHeThongAsync();
        Task<(bool ThanhCong, string ThongBao)> CapNhatCauHinhAsync(string maThamSo, string giaTri);
        Task<string> XuatBackupSqlAsync();
    }

    public class AdminBUS : IAdminBUS
    {
        private readonly NguoiDungDAL _nguoiDungDAL;
        private readonly DanhMucDAL _danhMucDAL;
        private readonly CauHoiDAL _cauHoiDAL;

        public AdminBUS(NguoiDungDAL nguoiDungDAL, DanhMucDAL danhMucDAL, CauHoiDAL cauHoiDAL)
        {
            _nguoiDungDAL = nguoiDungDAL;
            _danhMucDAL = danhMucDAL;
            _cauHoiDAL = cauHoiDAL;
        }

        public async Task<List<NguoiDung>> LayDanhSachNguoiDungAsync()
            => await _nguoiDungDAL.LayTatCaAsync();

        public async Task<(bool ThanhCong, string ThongBao)> CapNhatQuyenVaTrangThaiAsync(int userId, int vaiTroId, string trangThai, int? khoaBoMonId = null)
        {
            var user = await _nguoiDungDAL.LayTheoIdAsync(userId);
            if (user == null) return (false, "Không tìm thấy người dùng.");

            var vaiTro = await _nguoiDungDAL.LayDanhSachVaiTroAsync();
            var vt = vaiTro.Find(v => v.Id == vaiTroId);
            if (vt == null) return (false, "Vai trò không hợp lệ.");

            // Tự động chuẩn hóa mã nhân viên theo vai trò mới nếu chưa khớp tiền tố
            string prefix = vt.TenVaiTro;
            if (!user.MaNhanVien.StartsWith(prefix))
            {
                user.MaNhanVien = await _nguoiDungDAL.SinhMaNhanVienMoiAsync(prefix, user.Id);
            }

            int? khoaBoMonCuId = user.KhoaBoMonId;
            bool ok = await _nguoiDungDAL.CapNhatQuyenVaTrangThaiAsync(userId, vaiTroId, trangThai, khoaBoMonId);
            if (!ok) return (false, "Cập nhật không thành công.");

            string ghiChuBoMon = string.Empty;
            if (khoaBoMonCuId != khoaBoMonId)
            {
                string? tenBoMonMoi = khoaBoMonId.HasValue
                    ? (await _nguoiDungDAL.LayKhoaBoMonTheoIdAsync(khoaBoMonId.Value))?.TenBoMon
                    : null;
                int soPhanCongDaGo = await _danhMucDAL.DonPhanCongKhacBoMonAsync(userId, khoaBoMonId, tenBoMonMoi);
                if (soPhanCongDaGo > 0)
                {
                    ghiChuBoMon = $" Đồng thời đã gỡ {soPhanCongDaGo} phân công môn học thuộc bộ môn cũ.";
                }
            }

            return (true, $"Đã cập nhật tài khoản sang vai trò '{vt.TenVaiTro}', trạng thái '{trangThai}' (Mã NV: {user.MaNhanVien}).{ghiChuBoMon}");
        }

        public async Task<string> SinhMaNhanVienMoiAsync(string prefix, int excludeUserId = 0)
            => await _nguoiDungDAL.SinhMaNhanVienMoiAsync(prefix, excludeUserId);

        public async Task<(bool ThanhCong, string ThongBao)> ThemKhoaBoMonAsync(KhoaBoMon kbm)
        {
            if (string.IsNullOrWhiteSpace(kbm.MaBoMon) || string.IsNullOrWhiteSpace(kbm.TenBoMon))
                return (false, "Vui lòng nhập đầy đủ Mã bộ môn và Tên bộ môn.");

            var list = await _nguoiDungDAL.LayDanhSachKhoaBoMonAsync();
            if (list.Exists(k => k.MaBoMon == kbm.MaBoMon))
                return (false, $"Mã bộ môn '{kbm.MaBoMon}' đã tồn tại.");

            await _nguoiDungDAL.ThemKhoaBoMonAsync(kbm);
            return (true, "Thêm mới Bộ môn / Khoa thành công!");
        }

        public async Task<(bool ThanhCong, string ThongBao)> ThemMonHocAsync(MonHoc monHoc)
        {
            if (string.IsNullOrWhiteSpace(monHoc.MaMonHoc) || string.IsNullOrWhiteSpace(monHoc.TenMonHoc))
                return (false, "Vui lòng nhập đầy đủ Mã môn học và Tên môn học.");

            var ds = await _danhMucDAL.LayDanhSachMonHocAsync();
            if (ds.Exists(m => m.MaMonHoc == monHoc.MaMonHoc))
                return (false, $"Mã môn học '{monHoc.MaMonHoc}' đã tồn tại.");

            await _danhMucDAL.ThemMonHocAsync(monHoc);
            return (true, "Thêm mới môn học thành công!");
        }

        public async Task<(bool ThanhCong, string ThongBao)> ThemChuongAsync(Chuong chuong)
        {
            if (string.IsNullOrWhiteSpace(chuong.TenChuong))
                return (false, "Tên chương không được để trống.");

            await _danhMucDAL.ThemChuongAsync(chuong);
            return (true, "Thêm chương mới thành công!");
        }

        public async Task<(bool ThanhCong, string ThongBao)> PhanCongGiangDayAsync(int nguoiDungId, int monHocId, string vaiTroMonHoc)
        {
            bool ok = await _danhMucDAL.PhanCongGiangDayAsync(nguoiDungId, monHocId, vaiTroMonHoc);
            return ok ? (true, "Phân công giảng dạy môn học thành công!") : (false, "Phân công thất bại.");
        }

        public async Task<List<CauHinhHeThong>> LayCauHinhHeThongAsync()
            => await _danhMucDAL.LayDanhSachCauHinhAsync();

        public async Task<(bool ThanhCong, string ThongBao)> CapNhatCauHinhAsync(string maThamSo, string giaTri)
        {
            if (string.IsNullOrWhiteSpace(maThamSo)) return (false, "Mã tham số không hợp lệ.");
            bool ok = await _danhMucDAL.CapNhatCauHinhAsync(maThamSo, giaTri);
            return ok ? (true, "Cập nhật cấu hình hệ thống thành công!") : (false, "Cập nhật cấu hình thất bại.");
        }

        public async Task<string> XuatBackupSqlAsync()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"-- BACKUP CSDL QUAN_LY_DE_THI (ADO.NET) - {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine("USE quan_ly_de_thi;");

            var monHocs = await _danhMucDAL.LayDanhSachMonHocAsync();
            foreach (var m in monHocs)
            {
                sb.AppendLine($"INSERT IGNORE INTO MonHoc (Id, MaMonHoc, TenMonHoc, SoTinChi) VALUES ({m.Id}, '{m.MaMonHoc}', '{m.TenMonHoc.Replace("'", "''")}', {m.SoTinChi});");
            }

            var cauHoisTn = await _cauHoiDAL.LayDanhSachTracNghiemAsync();
            foreach (var c in cauHoisTn)
            {
                sb.AppendLine($"INSERT IGNORE INTO CauHoi (Id, NoiDung, LoaiCauHoi, MucDo, TrangThai, ChuongId, NguoiTaoId) VALUES ({c.Id}, '{c.NoiDung.Replace("'", "''")}', '{c.LoaiCauHoi}', '{c.MucDo}', '{c.TrangThai}', {c.ChuongId}, {c.NguoiTaoId});");
            }

            var cauHoisTl = await _cauHoiDAL.LayDanhSachTuLuanAsync();
            foreach (var c in cauHoisTl)
            {
                sb.AppendLine($"INSERT IGNORE INTO CauHoi (Id, NoiDung, LoaiCauHoi, MucDo, TrangThai, ChuongId, NguoiTaoId) VALUES ({c.Id}, '{c.NoiDung.Replace("'", "''")}', '{c.LoaiCauHoi}', '{c.MucDo}', '{c.TrangThai}', {c.ChuongId}, {c.NguoiTaoId});");
            }

            return sb.ToString();
        }
    }
}
