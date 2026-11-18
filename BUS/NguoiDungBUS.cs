using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using DAL;
using DTO;

namespace BUS
{
    public interface INguoiDungBUS
    {
        Task<NguoiDung?> LayTheoTenDangNhapAsync(string tenDangNhap);
        Task<NguoiDung?> LayTheoEmailAsync(string email);
        Task<NguoiDung?> LayTheoIdAsync(int id);
        Task<List<NguoiDung>> LayTatCaAsync();
        Task<bool> KiemTraTonTaiAsync(string tenDangNhap, string email);
        Task<int> ThemNguoiDungAsync(NguoiDung u);
        Task<bool> CapNhatMatKhauAsync(int id, string matKhauHash);
        Task<bool> CapNhatOTPAsync(int id, string? otp, DateTime? hanSuDung);
        Task<bool> CapNhatThongTinAsync(int id, string hoTen, string? sdt, string? boMon, int? khoaBoMonId);
        Task<bool> CapNhatEmailAsync(int id, string emailMoi);
        Task<bool> CapNhatQuyenVaTrangThaiAsync(int userId, int vaiTroId, string trangThai, int? khoaBoMonId);
        Task<List<VaiTro>> LayDanhSachVaiTroAsync();
        Task<VaiTro?> LayVaiTroTheoTenAsync(string tenVaiTro);
        Task<List<KhoaBoMon>> LayDanhSachKhoaBoMonAsync();
        Task<KhoaBoMon?> LayKhoaBoMonTheoIdAsync(int id);
        Task<int> ThemKhoaBoMonAsync(KhoaBoMon kbm);
        Task<string> SinhMaNhanVienMoiAsync(string prefix, int excludeUserId = 0);
    }

    public class NguoiDungBUS : INguoiDungBUS
    {
        private readonly NguoiDungDAL _nguoiDungDAL;

        public NguoiDungBUS(NguoiDungDAL nguoiDungDAL)
        {
            _nguoiDungDAL = nguoiDungDAL;
        }

        public async Task<NguoiDung?> LayTheoTenDangNhapAsync(string tenDangNhap)
            => await _nguoiDungDAL.LayTheoTenDangNhapAsync(tenDangNhap);

        public async Task<NguoiDung?> LayTheoEmailAsync(string email)
            => await _nguoiDungDAL.LayTheoEmailAsync(email);

        public async Task<NguoiDung?> LayTheoIdAsync(int id)
            => await _nguoiDungDAL.LayTheoIdAsync(id);

        public async Task<List<NguoiDung>> LayTatCaAsync()
            => await _nguoiDungDAL.LayTatCaAsync();

        public async Task<bool> KiemTraTonTaiAsync(string tenDangNhap, string email)
            => await _nguoiDungDAL.KiemTraTonTaiAsync(tenDangNhap, email);

        public async Task<int> ThemNguoiDungAsync(NguoiDung u)
            => await _nguoiDungDAL.ThemNguoiDungAsync(u);

        public async Task<bool> CapNhatMatKhauAsync(int id, string matKhauHash)
            => await _nguoiDungDAL.CapNhatMatKhauAsync(id, matKhauHash);

        public async Task<bool> CapNhatOTPAsync(int id, string? otp, DateTime? hanSuDung)
            => await _nguoiDungDAL.CapNhatOTPAsync(id, otp, hanSuDung);

        public async Task<bool> CapNhatThongTinAsync(int id, string hoTen, string? sdt, string? boMon, int? khoaBoMonId)
            => await _nguoiDungDAL.CapNhatThongTinAsync(id, hoTen, sdt, boMon, khoaBoMonId);

        public async Task<bool> CapNhatEmailAsync(int id, string emailMoi)
            => await _nguoiDungDAL.CapNhatEmailAsync(id, emailMoi);

        public async Task<bool> CapNhatQuyenVaTrangThaiAsync(int userId, int vaiTroId, string trangThai, int? khoaBoMonId)
            => await _nguoiDungDAL.CapNhatQuyenVaTrangThaiAsync(userId, vaiTroId, trangThai, khoaBoMonId);

        public async Task<List<VaiTro>> LayDanhSachVaiTroAsync()
            => await _nguoiDungDAL.LayDanhSachVaiTroAsync();

        public async Task<VaiTro?> LayVaiTroTheoTenAsync(string tenVaiTro)
            => await _nguoiDungDAL.LayVaiTroTheoTenAsync(tenVaiTro);

        public async Task<List<KhoaBoMon>> LayDanhSachKhoaBoMonAsync()
            => await _nguoiDungDAL.LayDanhSachKhoaBoMonAsync();

        public async Task<KhoaBoMon?> LayKhoaBoMonTheoIdAsync(int id)
            => await _nguoiDungDAL.LayKhoaBoMonTheoIdAsync(id);

        public async Task<int> ThemKhoaBoMonAsync(KhoaBoMon kbm)
            => await _nguoiDungDAL.ThemKhoaBoMonAsync(kbm);

        public async Task<string> SinhMaNhanVienMoiAsync(string prefix, int excludeUserId = 0)
            => await _nguoiDungDAL.SinhMaNhanVienMoiAsync(prefix, excludeUserId);
    }
}
