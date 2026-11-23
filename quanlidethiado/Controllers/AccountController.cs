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

            var (isLocked, remaining) = _lockoutService.KiemTraKhoa(tenDangNhap);
            if (isLocked && remaining.HasValue)
            {
                int phut = (int)remaining.Value.TotalMinutes;
                int giay = remaining.Value.Seconds;
                ViewBag.Error = $"Tài khoản tạm thời bị khóa do nhập sai mật khẩu quá 5 lần. Vui lòng thử lại sau {phut} phút {giay} giây.";
                return View();
            }

            var user = await _nguoiDungBUS.LayTheoTenDangNhapAsync(tenDangNhap);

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
                ViewBag.ThongBaoOTP = $"Mã OTP xác thực: {otp} (Hiệu lực 5 phút). Lưu ý máy chủ: {msg}";
            }

            return View("ForgotPassword");
        }

        [HttpPost]
        public async Task<IActionResult> ForgotPassword(string email, string maOtp, string matKhauMoi)
        {
            var user = await _nguoiDungBUS.LayTheoEmailAsync(email);
            if (user == null || !user.XacThucOTP(maOtp))
            {
                ViewBag.Email = email;
                ViewBag.Error = "Mã xác minh OTP không chính xác hoặc đã hết hạn (quá 5 phút).";
                return View();
            }

            var (hopLe, thongBaoLoi) = NguoiDung.KiemTraMatKhauBaoMatCao(matKhauMoi);
            if (!hopLe)
            {
                ViewBag.Email = email;
                ViewBag.Error = thongBaoLoi;
                return View();
            }

            user.DatLaiMatKhau(matKhauMoi);
            await _nguoiDungBUS.CapNhatMatKhauAsync(user.Id, user.MatKhauHash);

            await _nhatKyBUS.GhiNhatKyAsync(user.Id, "Khôi phục mật khẩu bằng mã OTP");

            TempData["Success"] = "Đặt lại mật khẩu mới thành công! Vui lòng đăng nhập.";
            return RedirectToAction("Login");
        }

        [HttpGet]
        [PhanQuyen]
        public async Task<IActionResult> Profile()
        {
            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var user = await _nguoiDungBUS.LayTheoIdAsync(userId);
            if (user == null) return RedirectToAction("Login");

            var dsKhoa = await _nguoiDungBUS.LayDanhSachKhoaBoMonAsync();
            ViewBag.DanhSachBoMon = dsKhoa
                .OrderBy(k => k.KhoaTrucThuoc)
                .ThenBy(k => k.TenBoMon)
                .ToList();

            return View(user);
        }

        [HttpPost]
        [PhanQuyen]
        public async Task<IActionResult> GuiOtpDoiEmail(string emailMoi)
        {
            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            if (string.IsNullOrWhiteSpace(emailMoi))
                return Json(new { success = false, message = "Email mới không được để trống." });

            emailMoi = emailMoi.Trim();
            var daTonTai = await _nguoiDungBUS.LayTheoEmailAsync(emailMoi);
            if (daTonTai != null && daTonTai.Id != userId)
                return Json(new { success = false, message = $"Email '{emailMoi}' đã được sử dụng bởi một tài khoản khác." });

            var user = await _nguoiDungBUS.LayTheoIdAsync(userId);
            if (user == null)
                return Json(new { success = false, message = "Không tìm thấy thông tin tài khoản." });

            string otp = user.TaoMaOTP();
            await _nguoiDungBUS.CapNhatOTPAsync(user.Id, user.MaOTP, user.HanSuDungOTP);

            var (sent, msg) = await _emailService.SendOtpChangeEmailAsync(emailMoi, user.HoTen, otp);

            if (sent)
            {
                return Json(new
                {
                    success = true,
                    otp = otp,
                    message = $"Mã OTP xác thực đã được gửi thành công về địa chỉ email mới ({emailMoi}). Vui lòng kiểm tra hộp thư."
                });
            }
            else
            {
                return Json(new
                {
                    success = true,
                    otp = otp,
                    message = $"Mã OTP xác thực ({otp}) đã được tạo (hiệu lực 5 phút). Lưu ý máy chủ: {msg}"
                });
            }
        }

        [HttpPost]
        [PhanQuyen]
        public async Task<IActionResult> UpdateProfile(string hoTen, string email, string? soDienThoai, string? maOtp)
        {
            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var user = await _nguoiDungBUS.LayTheoIdAsync(userId);
            if (user == null) return RedirectToAction("Login");

            if (string.IsNullOrWhiteSpace(email))
            {
                TempData["Error"] = "Email công vụ không được để trống.";
                return RedirectToAction("Profile");
            }

            email = email.Trim();
            bool coThayDoiEmail = !string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase);

            if (coThayDoiEmail)
            {
                var emailDaTonTai = await _nguoiDungBUS.LayTheoEmailAsync(email);
                if (emailDaTonTai != null && emailDaTonTai.Id != userId)
                {
                    TempData["Error"] = $"Email '{email}' đã được đăng ký bởi tài khoản khác trong hệ thống.";
                    return RedirectToAction("Profile");
                }

                if (string.IsNullOrWhiteSpace(maOtp) || !user.XacThucOTP(maOtp))
                {
                    TempData["Error"] = "Thay đổi Email công vụ bắt buộc phải nhập đúng mã OTP xác thực (còn trong hạn 5 phút).";
                    return RedirectToAction("Profile");
                }

                user.Email = email;
                user.XoaMaOTP();
            }

            user.HoTen = (hoTen ?? string.Empty).Trim();
            user.SoDienThoai = (soDienThoai ?? string.Empty).Trim();

            await _nguoiDungBUS.CapNhatThongTinAsync(user.Id, user.HoTen, user.SoDienThoai, user.BoMon, user.KhoaBoMonId);
            if (coThayDoiEmail)
            {
                await _nguoiDungBUS.CapNhatEmailAsync(user.Id, user.Email);
            }
            await _nguoiDungBUS.CapNhatOTPAsync(user.Id, null, null);

            HttpContext.Session.SetString("HoTen", user.HoTen);

            string thongBao = coThayDoiEmail
                ? "Cập nhật hồ sơ và xác thực thay đổi Email công vụ thành công."
                : "Cập nhật thông tin cá nhân thành công.";

            await _nhatKyBUS.GhiNhatKyAsync(userId, "Cập nhật thông tin hồ sơ cá nhân", thongBao);
            TempData["Success"] = thongBao;
            return RedirectToAction("Profile");
        }

        [HttpPost]
        [PhanQuyen]
        public async Task<IActionResult> ChangePassword(string matKhauCu, string matKhauMoi, string xacNhanMatKhau)
        {
            matKhauCu = (matKhauCu ?? string.Empty).Trim();
            matKhauMoi = (matKhauMoi ?? string.Empty).Trim();
            xacNhanMatKhau = (xacNhanMatKhau ?? string.Empty).Trim();

            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var user = await _nguoiDungBUS.LayTheoIdAsync(userId);
            if (user == null || !user.KiemTraMatKhau(matKhauCu, out _))
            {
                TempData["Error"] = "Mật khẩu hiện tại không chính xác.";
                return RedirectToAction("Profile");
            }
            if (matKhauMoi != xacNhanMatKhau)
            {
                TempData["Error"] = "Mật khẩu xác nhận không trùng khớp.";
                return RedirectToAction("Profile");
            }

            var (hopLe, thongBaoLoi) = NguoiDung.KiemTraMatKhauBaoMatCao(matKhauMoi);
            if (!hopLe)
            {
                TempData["Error"] = thongBaoLoi;
                return RedirectToAction("Profile");
            }

            user.ThietLapMatKhau(matKhauMoi);
            await _nguoiDungBUS.CapNhatMatKhauAsync(user.Id, user.MatKhauHash);
            await _nhatKyBUS.GhiNhatKyAsync(userId, "Đổi mật khẩu cá nhân (đã mã hóa băm PBKDF2)");

            TempData["Success"] = "Đổi mật khẩu thành công! Mật khẩu mới của bạn đã được cập nhật an toàn.";
            return RedirectToAction("Profile");
        }

        public IActionResult AccessDenied() => View();

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }
    }
}
