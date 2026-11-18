using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using BUS;
using DTO;
using quanlidethiado.Filters;

namespace quanlidethiado.Controllers
{
    [PhanQuyen("Admin")]
    public class AdminController : Controller
    {
        private readonly IAdminBUS _adminBUS;
        private readonly INguoiDungBUS _nguoiDungBUS;
        private readonly IDanhMucBUS _danhMucBUS;
        private readonly INhatKyBUS _nhatKyBUS;

        public AdminController(
            IAdminBUS adminBUS,
            INguoiDungBUS nguoiDungBUS,
            IDanhMucBUS danhMucBUS,
            INhatKyBUS nhatKyBUS)
        {
            _adminBUS = adminBUS;
            _nguoiDungBUS = nguoiDungBUS;
            _danhMucBUS = danhMucBUS;
            _nhatKyBUS = nhatKyBUS;
        }

        [HttpGet]
        public async Task<IActionResult> NguoiDung()
        {
            ViewBag.DanhSachVaiTro = await _nguoiDungBUS.LayDanhSachVaiTroAsync();
            var dsKhoa = await _nguoiDungBUS.LayDanhSachKhoaBoMonAsync();
            ViewBag.DanhSachBoMon = dsKhoa
                .OrderBy(k => k.KhoaTrucThuoc)
                .ThenBy(k => k.TenBoMon)
                .ToList();
            var users = await _adminBUS.LayDanhSachNguoiDungAsync();
            return View(users);
        }

        [HttpPost]
        public async Task<IActionResult> TaoNguoiDung(
            string tenDangNhap,
            string hoTen,
            string email,
            string? soDienThoai,
            int vaiTroId,
            int? khoaBoMonId,
            string matKhau,
            string? trangThai)
        {
            int adminId = HttpContext.Session.GetInt32("UserId")!.Value;

            tenDangNhap = (tenDangNhap ?? string.Empty).Trim();
            hoTen = (hoTen ?? string.Empty).Trim();
            email = (email ?? string.Empty).Trim();
            soDienThoai = (soDienThoai ?? string.Empty).Trim();
            matKhau = (matKhau ?? string.Empty).Trim();
            trangThai = string.IsNullOrWhiteSpace(trangThai) ? "HoatDong" : trangThai.Trim();

            if (string.IsNullOrWhiteSpace(tenDangNhap) || string.IsNullOrWhiteSpace(hoTen) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(matKhau))
            {
                TempData["Error"] = "Vui lòng nhập đầy đủ các trường thông tin bắt buộc.";
                return RedirectToAction("NguoiDung");
            }

            if (await _nguoiDungBUS.KiemTraTonTaiAsync(tenDangNhap, email))
            {
                TempData["Error"] = "Tên đăng nhập hoặc Email công vụ này đã được sử dụng bởi một tài khoản khác.";
                return RedirectToAction("NguoiDung");
            }

            var (hopLePass, thongBaoPass) = DTO.NguoiDung.KiemTraMatKhauBaoMatCao(matKhau);
            if (!hopLePass)
            {
                TempData["Error"] = thongBaoPass;
                return RedirectToAction("NguoiDung");
            }

            var allRoles = await _nguoiDungBUS.LayDanhSachVaiTroAsync();
            var vaiTro = allRoles.Find(v => v.Id == vaiTroId);
            if (vaiTro == null)
            {
                TempData["Error"] = "Vai trò được chọn không hợp lệ.";
                return RedirectToAction("NguoiDung");
            }

            string prefix = vaiTro.TenVaiTro switch
            {
                "GV" => "GV",
                "TBM" => "TBM",
                "CBKT" => "KT",
                "Admin" => "AD",
                _ => "NV"
            };
            string maNvMoi = await _adminBUS.SinhMaNhanVienMoiAsync(prefix);

            string? boMon = null;
            if (khoaBoMonId.HasValue && khoaBoMonId.Value > 0)
            {
                var kbm = await _nguoiDungBUS.LayKhoaBoMonTheoIdAsync(khoaBoMonId.Value);
                boMon = kbm?.TenBoMon;
            }

            var userMoi = new DTO.NguoiDung
            {
                TenDangNhap = tenDangNhap,
                HoTen = hoTen,
                Email = email,
                SoDienThoai = string.IsNullOrEmpty(soDienThoai) ? null : soDienThoai,
                VaiTroId = vaiTroId,
                KhoaBoMonId = (khoaBoMonId.HasValue && khoaBoMonId.Value > 0) ? khoaBoMonId : null,
                BoMon = boMon,
                TrangThai = trangThai,
                MaNhanVien = maNvMoi,
                NgayTao = DateTime.Now
            };

            userMoi.ThietLapMatKhau(matKhau);

            await _nguoiDungBUS.ThemNguoiDungAsync(userMoi);

            await _nhatKyBUS.GhiNhatKyAsync(adminId, $"Admin khởi tạo tài khoản mới: {tenDangNhap} ({maNvMoi}) - Vai trò: {vaiTro.TenVaiTro}");
            TempData["Success"] = $"Đã tạo thành công tài khoản '{tenDangNhap}'! Mã nhân viên được cấp tự động: {maNvMoi}.";
            return RedirectToAction("NguoiDung");
        }

        [HttpGet]
        public IActionResult TaiFileMauNguoiDung()
        {
            var sb = new StringBuilder();
            sb.AppendLine("TenDangNhap,HoTen,Email,SoDienThoai,VaiTro,BoMon,MatKhau");
            sb.AppendLine("nguyenhoang,Nguyễn Huy Hoàng,hoang.nh@vnuf.edu.vn,0912345678,GV,Bộ môn Hệ thống thông tin,Vnuf@2026!");
            sb.AppendLine("lethithao,Lê Thị Thảo,thao.lt@vnuf.edu.vn,0987654321,TBM,Bộ môn Khoa học máy tính,Vnuf@2026!");
            sb.AppendLine("tranduchai,Trần Đức Hải,hai.td@vnuf.edu.vn,0901234567,CBKT,Phòng Khảo thí & ĐBCL,Vnuf@2026!");

            byte[] bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
            return File(bytes, "text/csv; charset=utf-8", "Mau_Danh_Sach_Nguoi_Dung_VNUF.csv");
        }

        [HttpPost]
        public async Task<IActionResult> TaoNguoiDungHangLoat(
            IFormFile? fileImport,
            string? duLieuVanBan,
            string? vaiTroMacDinh,
            string? matKhauMacDinh,
            string? trangThaiMacDinh)
        {
            int adminId = HttpContext.Session.GetInt32("UserId")!.Value;
            var noiDung = new List<string>();

            if (fileImport != null && fileImport.Length > 0)
            {
                using var reader = new StreamReader(fileImport.OpenReadStream(), Encoding.UTF8);
                string? line;
                while ((line = await reader.ReadLineAsync()) != null)
                {
                    if (!string.IsNullOrWhiteSpace(line))
                        noiDung.Add(line.Trim());
                }
            }

            if (!string.IsNullOrWhiteSpace(duLieuVanBan))
            {
                var lines = duLieuVanBan.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);
                foreach (var l in lines)
                {
                    if (!string.IsNullOrWhiteSpace(l))
                        noiDung.Add(l.Trim());
                }
            }

            if (!noiDung.Any())
            {
                TempData["Error"] = "Vui lòng chọn file CSV/Excel hoặc dán danh sách tài khoản cần thêm.";
                return RedirectToAction("NguoiDung");
            }

            var allRoles = await _nguoiDungBUS.LayDanhSachVaiTroAsync();
            var allKhoaBoMons = await _nguoiDungBUS.LayDanhSachKhoaBoMonAsync();
            var defaultRole = allRoles.FirstOrDefault(r => r.TenVaiTro == (vaiTroMacDinh ?? "GV")) ?? allRoles.First();
            string defaultPass = string.IsNullOrWhiteSpace(matKhauMacDinh) ? "Vnuf@2026!" : matKhauMacDinh.Trim();
            string defaultStatus = string.IsNullOrWhiteSpace(trangThaiMacDinh) ? "HoatDong" : trangThaiMacDinh.Trim();

            var allUsers = await _nguoiDungBUS.LayTatCaAsync();
            var existingUsernames = new HashSet<string>(allUsers.Select(u => u.TenDangNhap.ToLower()));
            var existingEmails = new HashSet<string>(allUsers.Select(u => u.Email.ToLower()));
            var existingCodes = new HashSet<string>(allUsers.Where(u => !string.IsNullOrEmpty(u.MaNhanVien)).Select(u => u.MaNhanVien.Trim()), StringComparer.OrdinalIgnoreCase);

            var danhSachThanhCong = new List<DTO.NguoiDung>();
            var danhSachLoi = new List<string>();

            int dongIndex = 0;
            foreach (var rawLine in noiDung)
            {
                dongIndex++;
                string line = rawLine.Trim();
                if (string.IsNullOrWhiteSpace(line)) continue;

                char delim = ',';
                if (line.Contains('\t')) delim = '\t';
                else if (line.Contains(';')) delim = ';';

                var parts = line.Split(delim).Select(p => p.Trim().Trim('"')).ToArray();

                if (parts.Length > 0 && (parts[0].Equals("TenDangNhap", StringComparison.OrdinalIgnoreCase) || parts[0].Equals("Tên đăng nhập", StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                if (parts.Length < 3)
                {
                    danhSachLoi.Add($"Dòng {dongIndex}: Thiếu thông tin (Cần tối thiểu: Tên đăng nhập, Họ tên, Email).");
                    continue;
                }

                string tenDangNhap = parts[0];
                string hoTen = parts[1];
                string email = parts[2];
                string soDienThoai = parts.Length > 3 ? parts[3] : string.Empty;
                string vaiTroCode = parts.Length > 4 ? parts[4] : string.Empty;
                string boMonName = parts.Length > 5 ? parts[5] : string.Empty;
                string matKhau = parts.Length > 6 && !string.IsNullOrWhiteSpace(parts[6]) ? parts[6] : defaultPass;

                if (string.IsNullOrWhiteSpace(tenDangNhap) || string.IsNullOrWhiteSpace(hoTen) || string.IsNullOrWhiteSpace(email))
                {
                    danhSachLoi.Add($"Dòng {dongIndex}: Tên đăng nhập, họ tên hoặc email bị để trống.");
                    continue;
                }

                if (existingUsernames.Contains(tenDangNhap.ToLower()))
                {
                    danhSachLoi.Add($"Dòng {dongIndex}: Tên đăng nhập '{tenDangNhap}' đã tồn tại.");
                    continue;
                }

                if (existingEmails.Contains(email.ToLower()))
                {
                    danhSachLoi.Add($"Dòng {dongIndex}: Email '{email}' đã được sử dụng.");
                    continue;
                }

                var role = allRoles.FirstOrDefault(r => r.TenVaiTro.Equals(vaiTroCode, StringComparison.OrdinalIgnoreCase)) ?? defaultRole;

                string prefix = role.TenVaiTro switch
                {
                    "GV" => "GV",
                    "TBM" => "TBM",
                    "CBKT" => "KT",
                    "Admin" => "AD",
                    _ => "NV"
                };

                string maNv = string.Empty;
                for (int num = 1; num <= 9999; num++)
                {
                    string candidate = $"{prefix}{num:D2}";
                    if (!existingCodes.Contains(candidate))
                    {
                        maNv = candidate;
                        existingCodes.Add(candidate);
                        break;
                    }
                }
                if (string.IsNullOrEmpty(maNv))
                {
                    maNv = $"{prefix}{DateTime.Now:yyyyMMddHHmmss}{dongIndex}";
                    existingCodes.Add(maNv);
                }

                KhoaBoMon? kbm = null;
                if (!string.IsNullOrWhiteSpace(boMonName))
                {
                    kbm = allKhoaBoMons.FirstOrDefault(k => k.TenBoMon.Contains(boMonName, StringComparison.OrdinalIgnoreCase) || k.MaBoMon.Equals(boMonName, StringComparison.OrdinalIgnoreCase));
                }

                var (hopLePass, _) = DTO.NguoiDung.KiemTraMatKhauBaoMatCao(matKhau);
                if (!hopLePass)
                {
                    matKhau = defaultPass;
                }

                var user = new DTO.NguoiDung
                {
                    TenDangNhap = tenDangNhap,
                    HoTen = hoTen,
                    Email = email,
                    SoDienThoai = string.IsNullOrEmpty(soDienThoai) ? null : soDienThoai,
                    VaiTroId = role.Id,
                    KhoaBoMonId = kbm?.Id,
                    BoMon = kbm?.TenBoMon ?? (string.IsNullOrWhiteSpace(boMonName) ? null : boMonName),
                    TrangThai = defaultStatus,
                    MaNhanVien = maNv,
                    NgayTao = DateTime.Now
                };
                user.ThietLapMatKhau(matKhau);

                await _nguoiDungBUS.ThemNguoiDungAsync(user);
                danhSachThanhCong.Add(user);
                existingUsernames.Add(tenDangNhap.ToLower());
                existingEmails.Add(email.ToLower());
            }

            if (danhSachThanhCong.Any())
            {
                await _nhatKyBUS.GhiNhatKyAsync(adminId, $"Admin thêm hàng loạt {danhSachThanhCong.Count} tài khoản nhân sự.");
            }

            if (danhSachThanhCong.Any() && !danhSachLoi.Any())
            {
                TempData["Success"] = $"Đã thêm thành công tất cả {danhSachThanhCong.Count} tài khoản nhân sự mới vào hệ thống!";
            }
            else if (danhSachThanhCong.Any() && danhSachLoi.Any())
            {
                TempData["Success"] = $"Đã thêm thành công {danhSachThanhCong.Count} tài khoản! ({danhSachLoi.Count} dòng bị bỏ qua do trùng hoặc không hợp lệ).";
                TempData["Error"] = string.Join(" | ", danhSachLoi.Take(3)) + (danhSachLoi.Count > 3 ? $" và {danhSachLoi.Count - 3} dòng khác..." : "");
            }
            else
            {
                TempData["Error"] = "Không thêm được tài khoản nào. Chi tiết: " + string.Join(" | ", danhSachLoi.Take(3));
            }

            return RedirectToAction("NguoiDung");
        }

        [HttpPost]
        public async Task<IActionResult> CapNhatNguoiDung(int userId, int vaiTroId, string trangThai, int? khoaBoMonId)
        {
            int adminId = HttpContext.Session.GetInt32("UserId")!.Value;

            if (userId == adminId)
            {
                TempData["Error"] = "Quản trị viên không được phép tự điều chỉnh vai trò hoặc trạng thái hoạt động của chính mình.";
                return RedirectToAction("NguoiDung");
            }

            var (ok, msg) = await _adminBUS.CapNhatQuyenVaTrangThaiAsync(userId, vaiTroId, trangThai, khoaBoMonId);
            if (ok)
            {
                await _nhatKyBUS.GhiNhatKyAsync(adminId, $"Cập nhật phân quyền & bộ môn tài khoản #{userId} -> {trangThai}");
                TempData["Success"] = msg;
            }
            else
            {
                TempData["Error"] = msg;
            }
            return RedirectToAction("NguoiDung");
        }

        [HttpGet]
        public async Task<IActionResult> DanhMuc()
        {
            ViewBag.DanhSachKhoaBoMon = await _nguoiDungBUS.LayDanhSachKhoaBoMonAsync();
            var allMon = await _danhMucBUS.LayDanhSachMonHocAsync();
            foreach (var m in allMon)
            {
                m.Chuongs = await _danhMucBUS.LayDanhSachChuongTheoMonAsync(m.Id);
            }
            ViewBag.DanhSachMonHoc = allMon;

            var allUsers = await _nguoiDungBUS.LayTatCaAsync();
            ViewBag.DanhSachGiangVien = allUsers
                .Where(u => u.VaiTro?.TenVaiTro == "GV" || u.VaiTro?.TenVaiTro == "TBM")
                .ToList();

            ViewBag.DanhSachPhanCong = await _danhMucBUS.LayDanhSachPhanCongAsync();
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ThemKhoaBoMon(string maBoMon, string tenBoMon, string khoaTrucThuoc)
        {
            var (ok, msg) = await _adminBUS.ThemKhoaBoMonAsync(new KhoaBoMon { MaBoMon = maBoMon, TenBoMon = tenBoMon, KhoaTrucThuoc = khoaTrucThuoc });
            if (ok) TempData["Success"] = msg;
            else TempData["Error"] = msg;
            return RedirectToAction("DanhMuc");
        }

        [HttpPost]
        public async Task<IActionResult> ThemMonHoc(string? maMonHoc, string tenMonHoc, int soTinChi, int? khoaBoMonId, string? boMonQuanLy)
        {
            KhoaBoMon? kbm = null;
            if (khoaBoMonId.HasValue && khoaBoMonId.Value > 0)
            {
                kbm = await _nguoiDungBUS.LayKhoaBoMonTheoIdAsync(khoaBoMonId.Value);
            }
            string tenBoMon = kbm?.TenBoMon ?? (!string.IsNullOrWhiteSpace(boMonQuanLy) ? boMonQuanLy : "Bộ môn chung");

            var (ok, msg) = await _adminBUS.ThemMonHocAsync(new MonHoc
            {
                MaMonHoc = maMonHoc ?? string.Empty,
                TenMonHoc = tenMonHoc,
                SoTinChi = soTinChi,
                KhoaBoMonId = kbm?.Id,
                BoMonQuanLy = tenBoMon
            });
            if (ok) TempData["Success"] = msg;
            else TempData["Error"] = msg;
            return RedirectToAction("DanhMuc");
        }

        [HttpPost]
        public async Task<IActionResult> ThemChuong(int monHocId, string tenChuong, int thuTuChuong)
        {
            if (monHocId <= 0)
            {
                TempData["Error"] = "Vui lòng chọn môn học cần thêm chương.";
                return RedirectToAction("DanhMuc");
            }
            var (ok, msg) = await _adminBUS.ThemChuongAsync(new Chuong { MonHocId = monHocId, TenChuong = tenChuong, ThuTuChuong = thuTuChuong });
            if (ok) TempData["Success"] = msg;
            else TempData["Error"] = msg;
            return RedirectToAction("DanhMuc");
        }

        [HttpPost]
        public async Task<IActionResult> PhanCong(int nguoiDungId, int monHocId, string vaiTroMonHoc)
        {
            if (nguoiDungId <= 0 || monHocId <= 0)
            {
                TempData["Error"] = "Vui lòng chọn đầy đủ Giảng viên và Môn học cần phân công.";
                return RedirectToAction("DanhMuc");
            }
            var (ok, msg) = await _adminBUS.PhanCongGiangDayAsync(nguoiDungId, monHocId, vaiTroMonHoc);
            if (ok) TempData["Success"] = msg;
            else TempData["Error"] = msg;
            return RedirectToAction("DanhMuc");
        }

        [HttpGet]
        public async Task<IActionResult> CauHinh()
        {
            var list = await _adminBUS.LayCauHinhHeThongAsync();
            return View(list);
        }

        [HttpPost]
        public async Task<IActionResult> CapNhatCauHinh(string maThamSo, string giaTri)
        {
            int adminId = HttpContext.Session.GetInt32("UserId")!.Value;
            var (ok, msg) = await _adminBUS.CapNhatCauHinhAsync(maThamSo, giaTri);
            if (ok)
            {
                await _nhatKyBUS.GhiNhatKyAsync(adminId, $"Cập nhật cấu hình {maThamSo} = {giaTri}");
                TempData["Success"] = msg;
            }
            return RedirectToAction("CauHinh");
        }

        [HttpGet]
        public async Task<IActionResult> NhatKySaoLuu()
        {
            var logs = await _nhatKyBUS.LayDanhSachNhatKyAsync(100);
            return View(logs);
        }

        [HttpGet]
        public async Task<IActionResult> TaiBackupSql()
        {
            int adminId = HttpContext.Session.GetInt32("UserId")!.Value;
            var sql = await _adminBUS.XuatBackupSqlAsync();
            await _nhatKyBUS.GhiNhatKyAsync(adminId, "Sao lưu CSDL MySQL");
            return File(Encoding.UTF8.GetBytes(sql), "application/sql", $"Backup_QuanLyDeThi_{DateTime.Now:yyyyMMdd_HHmm}.sql");
        }
    }
}
