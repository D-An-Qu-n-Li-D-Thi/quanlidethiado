using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using BUS;
using DTO;
using quanlidethiado.Filters;

namespace quanlidethiado.Controllers
{
    public class AccountController : Controller
    {
        private readonly INguoiDungBUS _nguoiDungBUS;
        private readonly IDanhMucBUS _danhMucBUS;
        private readonly INhatKyBUS _nhatKyBUS;
        private readonly IEmailService _emailService;
        private readonly ILoginLockoutService _lockoutService;
        private readonly IAdminBUS _adminBUS;

        public AccountController(
            INguoiDungBUS nguoiDungBUS,
            IDanhMucBUS danhMucBUS,
            INhatKyBUS nhatKyBUS,
            IEmailService emailService,
            ILoginLockoutService lockoutService,
            IAdminBUS adminBUS)
        {
            _nguoiDungBUS = nguoiDungBUS;
            _danhMucBUS = danhMucBUS;
            _nhatKyBUS = nhatKyBUS;
            _emailService = emailService;
            _lockoutService = lockoutService;
            _adminBUS = adminBUS;
        }

        [HttpGet]
        public IActionResult Login() => View();

        [HttpPost]
        public async Task<IActionResult> Login(string tenDangNhap, string matKhau)
        {
            tenDangNhap = (tenDangNhap ?? string.Empty).Trim();
            matKhau = (matKhau ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(tenDangNhap) || string.IsNullOrWhiteSpace(matKhau))
            {
                ViewBag.Error = "Vui lòng nhập đầy đủ tên đăng nhập và mật khẩu.";
                return View();
            }

            // 1. Kiểm tra tài khoản có đang bị tạm khóa 10 phút do nhập sai quá 5 lần không
            var (isLocked, remaining) = _lockoutService.KiemTraKhoa(tenDangNhap);
            if (isLocked && remaining.HasValue)
            {
                int phut = (int)remaining.Value.TotalMinutes;
                int giay = remaining.Value.Seconds;
                ViewBag.Error = $"Tài khoản tạm thời bị khóa do nhập sai mật khẩu quá 5 lần. Vui lòng thử lại sau {phut} phút {giay} giây.";
                return View();
            }

            var user = await _nguoiDungBUS.LayTheoTenDangNhapAsync(tenDangNhap);

            // 2. Xác thực mật khẩu
            if (user == null || !user.KiemTraMatKhau(matKhau, out bool rehashNeeded))
            {
                var (failedCount, isNowLocked) = _lockoutService.GhiNhanDangNhapSai(tenDangNhap);

                if (isNowLocked)
                {
                    ViewBag.Error = "Bạn đã nhập sai mật khẩu 5 lần liên tiếp. Tài khoản đã bị tạm khóa 10 phút để phòng chống tấn công dò mật khẩu (Brute-force).";
                }
                else
                {
                    int conLai = 5 - failedCount;
                    ViewBag.Error = $"Tên đăng nhập hoặc mật khẩu không chính xác. Bạn còn {conLai} lần thử trước khi tài khoản bị khóa 10 phút.";
                }
                return View();
            }

            // 3. Đăng nhập thành công -> Reset lượt nhập sai về 0
            _lockoutService.ResetDangNhapSai(tenDangNhap);

            if (rehashNeeded)
            {
                user.ThietLapMatKhau(matKhau);
                await _nguoiDungBUS.CapNhatMatKhauAsync(user.Id, user.MatKhauHash);
            }

            if (user.TrangThai == "BiKhoa")
            {
                ViewBag.Error = "Tài khoản của bạn đã bị khóa, vui lòng liên hệ Quản trị viên.";
                return View();
            }

            if (user.TrangThai == "ChoDuyet")
            {
                ViewBag.Error = "Tài khoản đang chờ Quản trị viên phê duyệt.";
                return View();
            }

            string vaiTro = user.VaiTro?.TenVaiTro ?? "GV";

            HttpContext.Session.SetInt32("UserId", user.Id);
            HttpContext.Session.SetString("HoTen", user.HoTen);
            HttpContext.Session.SetString("VaiTro", vaiTro);

            await _nhatKyBUS.GhiNhatKyAsync(user.Id, "Đăng nhập hệ thống", $"Vai trò: {vaiTro}");
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public async Task<IActionResult> Register()
        {
            ViewBag.DanhSachBoMon = await _nguoiDungBUS.LayDanhSachKhoaBoMonAsync();
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(NguoiDung model)
        {
            model.TenDangNhap = (model.TenDangNhap ?? string.Empty).Trim();
            model.Email = (model.Email ?? string.Empty).Trim();
            model.HoTen = (model.HoTen ?? string.Empty).Trim();

            if (await _nguoiDungBUS.KiemTraTonTaiAsync(model.TenDangNhap, model.Email))
            {
                ViewBag.Error = "Tên đăng nhập hoặc Email này đã được sử dụng. Vui lòng chọn thông tin khác.";
                ViewBag.DanhSachBoMon = await _nguoiDungBUS.LayDanhSachKhoaBoMonAsync();
                return View(model);
            }

            if (model.KhoaBoMonId.HasValue)
            {
                var kbm = await _nguoiDungBUS.LayKhoaBoMonTheoIdAsync(model.KhoaBoMonId.Value);
                model.BoMon = kbm?.TenBoMon;
            }

            var (hopLePass, thongBaoPass) = NguoiDung.KiemTraMatKhauBaoMatCao(model.MatKhauHash);
            if (!hopLePass)
            {
                ViewBag.Error = thongBaoPass;
                ViewBag.DanhSachBoMon = await _nguoiDungBUS.LayDanhSachKhoaBoMonAsync();
                return View(model);
            }

            var vaiTroGv = await _nguoiDungBUS.LayVaiTroTheoTenAsync("GV");
            model.VaiTroId = vaiTroGv?.Id ?? 2;
            model.TrangThai = "ChoDuyet";
            model.NgayTao = DateTime.Now;

            model.MaNhanVien = await _adminBUS.SinhMaNhanVienMoiAsync("GV");

            string plainPass = model.MatKhauHash;
            model.ThietLapMatKhau(plainPass);

            await _nguoiDungBUS.ThemNguoiDungAsync(model);

            if (!string.IsNullOrWhiteSpace(model.Email))
            {
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await _emailService.SendRegisterWelcomeAsync(model.Email, model.HoTen, model.TenDangNhap);
                    }
                    catch { }
                });
            }

            TempData["Success"] = $"Đăng ký tài khoản thành công! Mã nhân viên được cấp tự động: {model.MaNhanVien}. Vui lòng chờ Quản trị viên phê duyệt hồ sơ.";
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult ForgotPassword() => View();

        [HttpPost]
        public async Task<IActionResult> GuiMaOTP(string email)
        {
            var user = await _nguoiDungBUS.LayTheoEmailAsync(email);
            if (user == null)
            {
                ViewBag.Error = "Email chưa được đăng ký trong hệ thống.";
                return View("ForgotPassword");
            }

            string otp = user.TaoMaOTP();
            await _nguoiDungBUS.CapNhatOTPAsync(user.Id, user.MaOTP, user.HanSuDungOTP);

            var (sent, msg) = await _emailService.SendOtpResetPasswordAsync(email, user.HoTen, otp);

            ViewBag.Email = email;
            if (sent)
            {
                ViewBag.ThongBaoOTP = $"Đã gửi mã xác nhận OTP thành công về địa chỉ email {email}. Vui lòng kiểm tra hộp thư đến (hoặc hòm thư Spam).";
            }
            else
            {
                ViewBag.Error = $"Lỗi gửi mail: {msg}. (Mã OTP thử nghiệm nội bộ: {otp})";
            }

            return View("ForgotPassword");
        }

        [HttpPost]
        public async Task<IActionResult> XacNhanDoiMatKhau(string email, string otp, string matKhauMoi, string xacNhanMatKhau)
        {
            ViewBag.Email = email;

            if (matKhauMoi != xacNhanMatKhau)
            {
                ViewBag.Error = "Mật khẩu xác nhận không khớp.";
                return View("ForgotPassword");
            }

            var (hopLe, thongBaoLoi) = NguoiDung.KiemTraMatKhauBaoMatCao(matKhauMoi);
            if (!hopLe)
            {
                ViewBag.Error = thongBaoLoi;
                return View("ForgotPassword");
            }

            var user = await _nguoiDungBUS.LayTheoEmailAsync(email);
            if (user == null)
            {
                ViewBag.Error = "Không tìm thấy người dùng.";
                return View("ForgotPassword");
            }

            if (!user.XacThucOTP(otp))
            {
                ViewBag.Error = "Mã OTP không chính xác hoặc đã hết thời hạn hiệu lực (quá 5 phút).";
                return View("ForgotPassword");
            }

            user.DatLaiMatKhau(matKhauMoi);
            await _nguoiDungBUS.CapNhatMatKhauAsync(user.Id, user.MatKhauHash);

            await _nhatKyBUS.GhiNhatKyAsync(user.Id, "Khôi phục mật khẩu qua Email OTP");

            TempData["Success"] = "Đặt lại mật khẩu thành công! Bạn có thể đăng nhập ngay bằng mật khẩu mới.";
            return RedirectToAction("Login");
        }

        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue) return RedirectToAction("Login");

            var user = await _nguoiDungBUS.LayTheoIdAsync(userId.Value);
            if (user == null) return RedirectToAction("Login");

            ViewBag.DanhSachBoMon = await _nguoiDungBUS.LayDanhSachKhoaBoMonAsync();
            return View(user);
        }

        [HttpPost]
        public async Task<IActionResult> CapNhatThongTin(string hoTen, string? soDienThoai, string? boMon, int? khoaBoMonId)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue) return RedirectToAction("Login");

            var user = await _nguoiDungBUS.LayTheoIdAsync(userId.Value);
            if (user == null) return RedirectToAction("Login");

            hoTen = (hoTen ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(hoTen))
            {
                TempData["ErrorProfile"] = "Họ và tên không được để trống.";
                return RedirectToAction("Profile");
            }

            if (khoaBoMonId.HasValue)
            {
                var kbm = await _nguoiDungBUS.LayKhoaBoMonTheoIdAsync(khoaBoMonId.Value);
                boMon = kbm?.TenBoMon;
            }

            await _nguoiDungBUS.CapNhatThongTinAsync(userId.Value, hoTen, soDienThoai?.Trim(), boMon, khoaBoMonId);
            HttpContext.Session.SetString("HoTen", hoTen);

            await _nhatKyBUS.GhiNhatKyAsync(userId.Value, "Cập nhật hồ sơ cá nhân");
            TempData["SuccessProfile"] = "Cập nhật thông tin cá nhân thành công!";
            return RedirectToAction("Profile");
        }

        [HttpPost]
        public async Task<IActionResult> YeuCauDoiEmail(string emailMoi)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue) return RedirectToAction("Login");

            var user = await _nguoiDungBUS.LayTheoIdAsync(userId.Value);
            if (user == null) return RedirectToAction("Login");

            emailMoi = (emailMoi ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(emailMoi) || !emailMoi.Contains("@"))
            {
                TempData["ErrorEmail"] = "Địa chỉ email không đúng định dạng.";
                return RedirectToAction("Profile");
            }

            if (emailMoi.Equals(user.Email, StringComparison.OrdinalIgnoreCase))
            {
                TempData["ErrorEmail"] = "Email mới trùng với Email đang sử dụng.";
                return RedirectToAction("Profile");
            }

            var daTonTai = await _nguoiDungBUS.LayTheoEmailAsync(emailMoi);
            if (daTonTai != null)
            {
                TempData["ErrorEmail"] = "Địa chỉ email này đã được người dùng khác đăng ký trong hệ thống.";
                return RedirectToAction("Profile");
            }

            string otp = user.TaoMaOTP();
            await _nguoiDungBUS.CapNhatOTPAsync(user.Id, user.MaOTP, user.HanSuDungOTP);

            HttpContext.Session.SetString("PendingNewEmail", emailMoi);

            var (sent, msg) = await _emailService.SendOtpChangeEmailAsync(emailMoi, user.HoTen, otp);
            if (sent)
            {
                TempData["SuccessEmailOtp"] = $"Đã gửi mã xác nhận OTP đến {emailMoi}. Vui lòng nhập mã để hoàn tất đổi Email.";
            }
            else
            {
                TempData["ErrorEmail"] = $"Lỗi gửi mail: {msg}. (Mã OTP nội bộ: {otp})";
            }

            return RedirectToAction("Profile");
        }

        [HttpPost]
        public async Task<IActionResult> XacNhanDoiEmail(string otp)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue) return RedirectToAction("Login");

            var user = await _nguoiDungBUS.LayTheoIdAsync(userId.Value);
            if (user == null) return RedirectToAction("Login");

            string? emailMoi = HttpContext.Session.GetString("PendingNewEmail");
            if (string.IsNullOrEmpty(emailMoi))
            {
                TempData["ErrorEmail"] = "Phiên đổi email đã hết hạn hoặc không hợp lệ. Vui lòng thử lại.";
                return RedirectToAction("Profile");
            }

            if (!user.XacThucOTP(otp))
            {
                TempData["ErrorEmail"] = "Mã xác thực OTP không chính xác hoặc đã hết hạn (quá 5 phút).";
                return RedirectToAction("Profile");
            }

            string emailCu = user.Email;
            await _nguoiDungBUS.CapNhatEmailAsync(user.Id, emailMoi);
            await _nguoiDungBUS.CapNhatOTPAsync(user.Id, null, null);
            HttpContext.Session.Remove("PendingNewEmail");

            await _nhatKyBUS.GhiNhatKyAsync(userId.Value, "Thay đổi Email công vụ", $"Từ {emailCu} sang {emailMoi}");
            TempData["SuccessEmail"] = $"Cập nhật Email công vụ thành công ({emailMoi})!";
            return RedirectToAction("Profile");
        }

        [HttpPost]
        public async Task<IActionResult> DoiMatKhau(string matKhauCu, string matKhauMoi, string xacNhanMatKhau)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue) return RedirectToAction("Login");

            var user = await _nguoiDungBUS.LayTheoIdAsync(userId.Value);
            if (user == null) return RedirectToAction("Login");

            if (matKhauMoi != xacNhanMatKhau)
            {
                TempData["ErrorPassword"] = "Mật khẩu xác nhận không khớp.";
                return RedirectToAction("Profile");
            }

            if (!user.KiemTraMatKhau(matKhauCu, out _))
            {
                TempData["ErrorPassword"] = "Mật khẩu hiện tại không chính xác.";
                return RedirectToAction("Profile");
            }

            var (hopLe, thongBaoLoi) = NguoiDung.KiemTraMatKhauBaoMatCao(matKhauMoi);
            if (!hopLe)
            {
                TempData["ErrorPassword"] = thongBaoLoi;
                return RedirectToAction("Profile");
            }

            user.DatLaiMatKhau(matKhauMoi);
            await _nguoiDungBUS.CapNhatMatKhauAsync(user.Id, user.MatKhauHash);

            await _nhatKyBUS.GhiNhatKyAsync(userId.Value, "Đổi mật khẩu tài khoản");
            TempData["SuccessPassword"] = "Đổi mật khẩu thành công! Mật khẩu mới đã được kích hoạt.";
            return RedirectToAction("Profile");
        }

        public async Task<IActionResult> Logout()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId.HasValue)
            {
                await _nhatKyBUS.GhiNhatKyAsync(userId.Value, "Đăng xuất khỏi hệ thống");
            }
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }

        public IActionResult AccessDenied() => View();
    }
}
