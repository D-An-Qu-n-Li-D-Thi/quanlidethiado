using System;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace BUS
{
    public interface IEmailService
    {
        Task<(bool Success, string Message)> SendEmailAsync(string toEmail, string subject, string htmlBody);
        Task<(bool Success, string Message)> SendOtpResetPasswordAsync(string toEmail, string hoTen, string otp);
        Task<(bool Success, string Message)> SendOtpChangeEmailAsync(string toEmail, string hoTen, string otp);
        Task<(bool Success, string Message)> SendOtpChangePhoneAsync(string toEmail, string hoTen, string otp, string? sdtCu, string sdtMoi);
        Task<(bool Success, string Message)> SendRegisterWelcomeAsync(string toEmail, string hoTen, string username);
    }

    public class EmailService : IEmailService
    {
        private readonly IConfiguration _config;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration config, ILogger<EmailService> logger)
        {
            _config = config;
            _logger = logger;
        }

        public async Task<(bool Success, string Message)> SendEmailAsync(string toEmail, string subject, string htmlBody)
        {
            try
            {
                var smtpServer = _config["EmailSettings:SmtpServer"] ?? "smtp.gmail.com";
                var portStr = _config["EmailSettings:Port"] ?? "587";
                int.TryParse(portStr, out int port);
                if (port <= 0) port = 587;

                var senderEmail = _config["EmailSettings:SenderEmail"]?.Trim();
                var senderPassword = _config["EmailSettings:SenderPassword"]?.Trim();
                var senderName = _config["EmailSettings:SenderDisplayName"] ?? "Quản lý Đề thi VNUF";
                bool enableSsl = bool.TryParse(_config["EmailSettings:EnableSsl"], out bool ssl) ? ssl : true;

                if (string.IsNullOrWhiteSpace(senderEmail) || string.IsNullOrWhiteSpace(senderPassword))
                {
                    _logger.LogWarning("Chưa cấu hình tài khoản gửi Email (SenderEmail / SenderPassword) trong appsettings.json.");
                    return (false, "Hệ thống chưa được cấu hình tài khoản gửi Gmail SMTP (SenderEmail / SenderPassword trong appsettings.json).");
                }

                using var mailMessage = new MailMessage();
                mailMessage.From = new MailAddress(senderEmail, senderName);
                mailMessage.To.Add(toEmail);
                mailMessage.Subject = subject;
                mailMessage.Body = htmlBody;
                mailMessage.IsBodyHtml = true;

                using var smtpClient = new SmtpClient(smtpServer, port)
                {
                    Credentials = new NetworkCredential(senderEmail, senderPassword),
                    EnableSsl = enableSsl,
                    Timeout = 15000
                };

                await smtpClient.SendMailAsync(mailMessage);
                _logger.LogInformation("Đã gửi email thành công tới {ToEmail} với tiêu đề '{Subject}'", toEmail, subject);
                return (true, $"Đã gửi mã xác nhận thành công về hòm thư {toEmail}.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi gửi email qua SMTP tới {ToEmail}", toEmail);
                return (false, $"Lỗi gửi thư SMTP: {ex.Message}");
            }
        }

        public async Task<(bool Success, string Message)> SendOtpResetPasswordAsync(string toEmail, string hoTen, string otp)
        {
            string subject = $"[VNUF] Mã OTP khôi phục mật khẩu: {otp}";
            string body = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <style>
        body {{ font-family: 'Segoe UI', Arial, sans-serif; background-color: #f8f9fa; margin: 0; padding: 20px; }}
        .email-container {{ max-width: 580px; margin: 0 auto; background: #ffffff; border-radius: 12px; border: 1px solid #dadce0; overflow: hidden; }}
        .email-header {{ background: linear-gradient(135deg, #1a73e8, #0d47a1); color: #ffffff; padding: 24px; text-align: center; }}
        .email-body {{ padding: 30px 24px; color: #202124; line-height: 1.6; }}
        .otp-box {{ background: #e8f0fe; border: 2px dashed #1a73e8; border-radius: 8px; padding: 18px; text-align: center; margin: 24px 0; }}
        .otp-code {{ font-size: 32px; font-weight: bold; letter-spacing: 6px; color: #1a73e8; font-family: monospace; }}
        .footer {{ font-size: 12px; color: #70757a; text-align: center; padding: 16px; border-top: 1px solid #e8eaed; }}
    </style>
</head>
<body>
    <div class='email-container'>
        <div class='email-header'>
            <h2 style='margin:0; font-size: 20px;'>Hệ thống Quản lý Đề thi VNUF</h2>
            <div style='font-size: 13px; opacity: 0.85; margin-top: 4px;'>Trường Đại học Lâm nghiệp</div>
        </div>
        <div class='email-body'>
            <p>Kính gửi Thầy/Cô <strong>{hoTen}</strong>,</p>
            <p>Hệ thống nhận được yêu cầu cấp lại mật khẩu cho tài khoản liên kết với địa chỉ email này.</p>
            <p>Vui lòng sử dụng mã xác nhận OTP một lần dưới đây để thiết lập mật khẩu mới:</p>
            
            <div class='otp-box'>
                <div style='font-size: 12px; text-transform: uppercase; color: #5f6368; margin-bottom: 6px;'>Mã xác nhận OTP (Hiệu lực 5 phút)</div>
                <div class='otp-code'>{otp}</div>
            </div>

            <p style='color: #d93025; font-size: 13px;'>
                <strong>Lưu ý bảo mật:</strong> Không cung cấp mã OTP này cho bất kỳ ai. Nếu Thầy/Cô không yêu cầu đặt lại mật khẩu, vui lòng bỏ qua email này.
            </p>
        </div>
        <div class='footer'>
            Email tự động từ Hệ thống Khảo thí & Quản lý Đề thi - Trường Đại học Lâm nghiệp.
        </div>
    </div>
</body>
</html>";
            return await SendEmailAsync(toEmail, subject, body);
        }

        public async Task<(bool Success, string Message)> SendOtpChangeEmailAsync(string toEmail, string hoTen, string otp)
        {
            string subject = $"[VNUF] Mã OTP xác nhận thay đổi Email công vụ: {otp}";
            string body = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <style>
        body {{ font-family: 'Segoe UI', Arial, sans-serif; background-color: #f8f9fa; margin: 0; padding: 20px; }}
        .email-container {{ max-width: 580px; margin: 0 auto; background: #ffffff; border-radius: 12px; border: 1px solid #dadce0; overflow: hidden; }}
        .email-header {{ background: linear-gradient(135deg, #1a73e8, #0d47a1); color: #ffffff; padding: 24px; text-align: center; }}
        .email-body {{ padding: 30px 24px; color: #202124; line-height: 1.6; }}
        .otp-box {{ background: #e8f0fe; border: 2px dashed #1a73e8; border-radius: 8px; padding: 18px; text-align: center; margin: 24px 0; }}
        .otp-code {{ font-size: 32px; font-weight: bold; letter-spacing: 6px; color: #1a73e8; font-family: monospace; }}
        .footer {{ font-size: 12px; color: #70757a; text-align: center; padding: 16px; border-top: 1px solid #e8eaed; }}
    </style>
</head>
<body>
    <div class='email-container'>
        <div class='email-header'>
            <h2 style='margin:0; font-size: 20px;'>Hệ thống Quản lý Đề thi VNUF</h2>
            <div style='font-size: 13px; opacity: 0.85; margin-top: 4px;'>Trường Đại học Lâm nghiệp</div>
        </div>
        <div class='email-body'>
            <p>Kính gửi Thầy/Cô <strong>{hoTen}</strong>,</p>
            <p>Bạn vừa thực hiện thao tác cập nhật địa chỉ Email công vụ mới (<strong>{toEmail}</strong>) trên Hệ thống Quản lý Đề thi VNUF.</p>
            <p>Để đảm bảo tính xác thực và an toàn thông tin, vui lòng nhập mã OTP sau vào giao diện hồ sơ:</p>
            
            <div class='otp-box'>
                <div style='font-size: 12px; text-transform: uppercase; color: #5f6368; margin-bottom: 6px;'>Mã xác thực OTP (Hiệu lực 5 phút)</div>
                <div class='otp-code'>{otp}</div>
            </div>

            <p style='color: #5f6368; font-size: 13px;'>
                Nếu Thầy/Cô không yêu cầu thay đổi thông tin này, vui lòng liên hệ ngay với Quản trị viên để kiểm tra an toàn tài khoản.
            </p>
        </div>
        <div class='footer'>
            Email tự động từ Hệ thống Khảo thí & Quản lý Đề thi - Trường Đại học Lâm nghiệp.
        </div>
    </div>
</body>
</html>";
            return await SendEmailAsync(toEmail, subject, body);
        }

        public async Task<(bool Success, string Message)> SendOtpChangePhoneAsync(string toEmail, string hoTen, string otp, string? sdtCu, string sdtMoi)
        {
            bool laLanDau = string.IsNullOrWhiteSpace(sdtCu);
            string subject = laLanDau 
                ? $"[VNUF] Mã OTP xác nhận liên kết Số điện thoại nhận OTP: {otp}"
                : $"[CẢNH BÁO BẢO MẬT VNUF] Mã OTP xác thực thay đổi Số điện thoại nhận OTP: {otp}";

            string moTa = laLanDau
                ? $"Hệ thống nhận được yêu cầu <strong>liên kết Số điện thoại nhận OTP mới</strong>: <strong>{sdtMoi}</strong> cho tài khoản của bạn."
                : $"Hệ thống nhận được yêu cầu <strong>thay đổi Số điện thoại nhận OTP</strong> từ số cũ <strong>{sdtCu}</strong> sang số mới <strong>{sdtMoi}</strong>.";

            string canhBao = laLanDau
                ? "Số điện thoại này sẽ được sử dụng để nhận mã OTP bảo mật cho các giao dịch và thao tác quan trọng trên hệ thống."
                : "<strong style='color:#d93025;'>CẢNH BÁO BẢO MẬT:</strong> Nếu Thầy/Cô KHÔNG thực hiện yêu cầu này, có thể tài khoản của bạn đang bị kẻ gian truy cập trái phép nhằm chiếm quyền nhận mã OTP. Vui lòng đổi mật khẩu ngay lập tức hoặc liên hệ Ban Quản trị viên hệ thống.";

            string body = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <style>
        body {{ font-family: 'Segoe UI', Arial, sans-serif; background-color: #f8f9fa; margin: 0; padding: 20px; }}
        .email-container {{ max-width: 580px; margin: 0 auto; background: #ffffff; border-radius: 12px; border: 1px solid #dadce0; overflow: hidden; }}
        .email-header {{ background: linear-gradient(135deg, {(laLanDau ? "#1a73e8, #0d47a1" : "#d93025, #b31412")}); color: #ffffff; padding: 24px; text-align: center; }}
        .email-body {{ padding: 30px 24px; color: #202124; line-height: 1.6; }}
        .otp-box {{ background: #fef7e0; border: 2px dashed #f2994a; border-radius: 8px; padding: 18px; text-align: center; margin: 24px 0; }}
        .otp-code {{ font-size: 32px; font-weight: bold; letter-spacing: 6px; color: #d93025; font-family: monospace; }}
        .info-box {{ background: #f8f9fa; border: 1px solid #e8eaed; border-radius: 8px; padding: 14px; margin: 16px 0; font-size: 14px; }}
        .footer {{ font-size: 12px; color: #70757a; text-align: center; padding: 16px; border-top: 1px solid #e8eaed; }}
    </style>
</head>
<body>
    <div class='email-container'>
        <div class='email-header'>
            <h2 style='margin:0; font-size: 20px;'>Hệ thống Quản lý Đề thi VNUF</h2>
            <div style='font-size: 13px; opacity: 0.9; margin-top: 4px;'>Bảo mật Xác thực 2 Lớp (OTP)</div>
        </div>
        <div class='email-body'>
            <p>Kính gửi Thầy/Cô <strong>{hoTen}</strong>,</p>
            <p>{moTa}</p>
            
            <div class='info-box'>
                {(string.IsNullOrEmpty(sdtCu) ? "" : $"<p style='margin:4px 0;'>• Số điện thoại hiện tại: <strong>{sdtCu}</strong></p>")}
                <p style='margin:4px 0;'>• Số điện thoại mới yêu cầu: <strong style='color:#1a73e8;'>{sdtMoi}</strong></p>
                <p style='margin:4px 0;'>• Thời điểm yêu cầu: <strong>{DateTime.Now:dd/MM/yyyy HH:mm:ss}</strong></p>
            </div>

            <p>Để hoàn tất xác thực và ngăn chặn kẻ gian thay đổi số điện thoại nhận mã OTP, vui lòng nhập mã xác thực một lần (OTP) dưới đây:</p>
            
            <div class='otp-box'>
                <div style='font-size: 12px; text-transform: uppercase; color: #70757a; margin-bottom: 6px;'>Mã xác thực OTP (Hiệu lực 5 phút)</div>
                <div class='otp-code'>{otp}</div>
            </div>

            <p style='font-size: 13px;'>{canhBao}</p>
        </div>
        <div class='footer'>
            Email bảo mật tự động từ Hệ thống Khảo thí & Quản lý Đề thi - Trường Đại học Lâm nghiệp.
        </div>
    </div>
</body>
</html>";
            return await SendEmailAsync(toEmail, subject, body);
        }

        public async Task<(bool Success, string Message)> SendRegisterWelcomeAsync(string toEmail, string hoTen, string username)
        {
            string subject = $"[VNUF] Tiếp nhận đăng ký tài khoản cán bộ/giảng viên: {username}";
            string body = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <style>
        body {{ font-family: 'Segoe UI', Arial, sans-serif; background-color: #f8f9fa; margin: 0; padding: 20px; }}
        .email-container {{ max-width: 580px; margin: 0 auto; background: #ffffff; border-radius: 12px; border: 1px solid #dadce0; overflow: hidden; }}
        .email-header {{ background: linear-gradient(135deg, #137333, #0d652d); color: #ffffff; padding: 24px; text-align: center; }}
        .email-body {{ padding: 30px 24px; color: #202124; line-height: 1.6; }}
        .info-card {{ background: #f8f9fa; border: 1px solid #dadce0; border-radius: 8px; padding: 16px; margin: 20px 0; }}
        .footer {{ font-size: 12px; color: #70757a; text-align: center; padding: 16px; border-top: 1px solid #e8eaed; }}
    </style>
</head>
<body>
    <div class='email-container'>
        <div class='email-header'>
            <h2 style='margin:0; font-size: 20px;'>Hệ thống Quản lý Đề thi VNUF</h2>
            <div style='font-size: 13px; opacity: 0.85; margin-top: 4px;'>Trường Đại học Lâm nghiệp</div>
        </div>
        <div class='email-body'>
            <p>Kính gửi Thầy/Cô <strong>{hoTen}</strong>,</p>
            <p>Hệ thống đã ghi nhận thông tin đăng ký tài khoản của Thầy/Cô với chi tiết sau:</p>
            
            <div class='info-card'>
                <p style='margin: 4px 0;'><strong>Tài khoản đăng nhập:</strong> {username}</p>
                <p style='margin: 4px 0;'><strong>Email công vụ:</strong> {toEmail}</p>
                <p style='margin: 4px 0;'><strong>Trạng thái:</strong> <span style='color: #b06000; font-weight: bold;'>Đang chờ Quản trị viên phê duyệt</span></p>
            </div>

            <p>Theo quy chế Khảo thí của Nhà trường, tài khoản mới tạo cần được Quản trị viên xác thực thông tin cán bộ trước khi kích hoạt quyền truy cập ngân hàng đề thi. Thầy/Cô sẽ có thể đăng nhập ngay sau khi được phê duyệt.</p>
        </div>
        <div class='footer'>
            Email tự động từ Hệ thống Khảo thí & Quản lý Đề thi - Trường Đại học Lâm nghiệp.
        </div>
    </div>
</body>
</html>";
            return await SendEmailAsync(toEmail, subject, body);
        }
    }
}
