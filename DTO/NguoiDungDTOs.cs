using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using Microsoft.AspNetCore.Identity;

namespace DTO
{
    [Table("VaiTro")]
    public class VaiTro
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(50)]
        public string TenVaiTro { get; set; } = string.Empty;

        [StringLength(255)]
        public string? MoTa { get; set; }

        public ICollection<NguoiDung> NguoiDungs { get; set; } = new List<NguoiDung>();
    }

    [Table("KhoaBoMon")]
    public class KhoaBoMon
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(20)]
        public string MaBoMon { get; set; } = string.Empty;

        [Required, StringLength(150)]
        public string TenBoMon { get; set; } = string.Empty;

        [Required, StringLength(150)]
        public string KhoaTrucThuoc { get; set; } = string.Empty;

        public ICollection<NguoiDung> NguoiDungs { get; set; } = new List<NguoiDung>();
    }

    [Table("NguoiDung")]
    public class NguoiDung
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(30)]
        public string MaNhanVien { get; set; } = string.Empty;

        [Required, StringLength(50)]
        public string TenDangNhap { get; set; } = string.Empty;

        [Required, StringLength(255)]
        public string MatKhauHash { get; set; } = string.Empty;

        [StringLength(10)]
        public string? MaOTP { get; set; }

        public DateTime? HanSuDungOTP { get; set; }

        [Required, StringLength(100)]
        public string HoTen { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string Email { get; set; } = string.Empty;

        [StringLength(20)]
        public string? SoDienThoai { get; set; }

        [StringLength(150)]
        public string? BoMon { get; set; }

        public int? KhoaBoMonId { get; set; }
        [ForeignKey("KhoaBoMonId")]
        public KhoaBoMon? KhoaBoMon { get; set; }

        [Required, StringLength(20)]
        public string TrangThai { get; set; } = "HoatDong";

        public DateTime NgayTao { get; set; } = DateTime.Now;

        public int VaiTroId { get; set; }
        [ForeignKey("VaiTroId")]
        public VaiTro? VaiTro { get; set; }

        public string TaoMaOTP()
        {
            MaOTP = Random.Shared.Next(100000, 999999).ToString();
            HanSuDungOTP = DateTime.Now.AddMinutes(5);
            return MaOTP;
        }

        public bool XacThucOTP(string otp)
        {
            if (string.IsNullOrEmpty(MaOTP) || !HanSuDungOTP.HasValue) return false;
            if (DateTime.Now > HanSuDungOTP.Value) return false;
            return MaOTP == otp.Trim();
        }

        private static readonly PasswordHasher<NguoiDung> _hasher = new PasswordHasher<NguoiDung>();

        public void ThietLapMatKhau(string plainPassword)
        {
            if (!string.IsNullOrWhiteSpace(plainPassword))
            {
                MatKhauHash = _hasher.HashPassword(this, plainPassword.Trim());
            }
            MaOTP = null;
            HanSuDungOTP = null;
        }

        public bool KiemTraMatKhau(string plainPassword, out bool rehashNeeded)
        {
            rehashNeeded = false;
            if (string.IsNullOrEmpty(MatKhauHash) || string.IsNullOrEmpty(plainPassword)) return false;

            plainPassword = plainPassword.Trim();

            if (MatKhauHash == plainPassword)
            {
                rehashNeeded = true;
                return true;
            }

            try
            {
                var result = _hasher.VerifyHashedPassword(this, MatKhauHash, plainPassword);
                if (result == PasswordVerificationResult.Success)
                {
                    return true;
                }
                if (result == PasswordVerificationResult.SuccessRehashNeeded)
                {
                    rehashNeeded = true;
                    return true;
                }
            }
            catch
            {
            }

            return false;
        }

        public void XoaMaOTP()
        {
            MaOTP = null;
            HanSuDungOTP = null;
        }

        public void DatLaiMatKhau(string matKhauMoi)
        {
            ThietLapMatKhau(matKhauMoi);
        }

        public static (bool HopLe, string ThongBaoLoi) KiemTraMatKhauBaoMatCao(string? password)
        {
            if (string.IsNullOrWhiteSpace(password))
                return (false, "Mật khẩu không được để trống.");

            password = password.Trim();

            if (password.Length < 8)
                return (false, "Mật khẩu bảo mật cao phải có độ dài tối thiểu từ 8 ký tự trở lên.");

            if (!password.Any(char.IsUpper))
                return (false, "Mật khẩu phải chứa ít nhất 1 chữ cái in hoa (A-Z).");

            if (!password.Any(char.IsLower))
                return (false, "Mật khẩu phải chứa ít nhất 1 chữ cái in thường (a-z).");

            if (!password.Any(char.IsDigit))
                return (false, "Mật khẩu phải chứa ít nhất 1 chữ số (0-9).");

            if (!password.Any(ch => !char.IsLetterOrDigit(ch)))
                return (false, "Mật khẩu phải chứa ít nhất 1 ký tự đặc biệt (ví dụ: @, #, $, %, !, *, &, v.v.).");

            return (true, string.Empty);
        }
    }
}
