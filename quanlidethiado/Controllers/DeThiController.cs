using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using BUS;
using DTO;
using quanlidethiado.Filters;

namespace quanlidethiado.Controllers
{
    [PhanQuyen("CBKT")]
    public class DeThiController : Controller
    {
        private readonly IDeThiBUS _deThiBUS;
        private readonly IMaTranBUS _maTranBUS;
        private readonly INguoiDungBUS _nguoiDungBUS;
        private readonly INhatKyBUS _nhatKyBUS;

        public DeThiController(
            IDeThiBUS deThiBUS,
            IMaTranBUS maTranBUS,
            INguoiDungBUS nguoiDungBUS,
            INhatKyBUS nhatKyBUS)
        {
            _deThiBUS = deThiBUS;
            _maTranBUS = maTranBUS;
            _nguoiDungBUS = nguoiDungBUS;
            _nhatKyBUS = nhatKyBUS;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var list = await _deThiBUS.LayDanhSachDeThiGocAsync();
            return View(list);
        }

        [HttpGet]
        public async Task<IActionResult> DotThi()
        {
            var allUsers = await _nguoiDungBUS.LayTatCaAsync();
            ViewBag.DanhSachCanBo = allUsers.Where(u => u.VaiTro?.TenVaiTro == "CBKT").ToList();
            var list = await _deThiBUS.LayDanhSachDotThiAsync();
            return View(list);
        }

        [HttpPost]
        public async Task<IActionResult> TaoDotThi(string maDotThi, string tenDotThi, string namHoc, string hocKy, DateTime ngayBatDau, DateTime ngayKetThuc, int canBoPhuTrachId)
        {
            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var (ok, msg) = await _deThiBUS.TaoDotThiAsync(new DotThi
            {
                MaDotThi = maDotThi,
                TenDotThi = tenDotThi,
                NamHoc = namHoc,
                HocKy = hocKy,
                NgayBatDau = ngayBatDau,
                NgayKetThuc = ngayKetThuc,
                CanBoPhuTrachId = canBoPhuTrachId
            });

            if (ok)
            {
                await _nhatKyBUS.GhiNhatKyAsync(userId, $"Tạo đợt thi mới: {maDotThi}");
                TempData["Success"] = msg;
            }
            else TempData["Error"] = msg;

            return RedirectToAction("DotThi");
        }

        [HttpPost]
        public async Task<IActionResult> CapNhatTrangThaiDotThi(int id, string trangThaiMoi)
        {
            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var (ok, msg) = await _deThiBUS.CapNhatTrangThaiDotThiAsync(id, trangThaiMoi);
            if (ok)
            {
                await _nhatKyBUS.GhiNhatKyAsync(userId, $"Cập nhật trạng thái đợt thi #{id} -> {trangThaiMoi}");
                TempData["Success"] = msg;
            }
            else TempData["Error"] = msg;

            return RedirectToAction("DotThi");
        }

        [HttpGet]
        public async Task<IActionResult> TaoTuDong()
        {
            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var allMaTran = await _maTranBUS.LayDanhSachMaTranAsync();
            ViewBag.DanhSachMaTran = allMaTran.Where(m => m.TrangThai == "DaDuyet").ToList();

            var allDotThi = await _deThiBUS.LayDanhSachDotThiAsync();
            ViewBag.DanhSachDotThi = allDotThi.Where(d => d.TrangThai == "DangMo" && d.CanBoPhuTrachId == userId).ToList();
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> TaoTuDong(int maTranId, int? dotThiId, string tenDeThi, string? hocKy, string? hocKyChon, string? namHocChon)
        {
            int userId = HttpContext.Session.GetInt32("UserId")!.Value;

            if (string.IsNullOrWhiteSpace(hocKy))
            {
                if (!string.IsNullOrWhiteSpace(hocKyChon) && !string.IsNullOrWhiteSpace(namHocChon))
                {
                    hocKy = $"{hocKyChon} {namHocChon}";
                }
                else
                {
                    hocKy = "HK1 2026-2027";
                }
            }

            var (ok, msg, deId) = await _deThiBUS.TaoDeThiTuDongAsync(maTranId, dotThiId, tenDeThi, hocKy.Trim(), userId);
            if (!ok)
            {
                TempData["Error"] = msg;
                return RedirectToAction("TaoTuDong");
            }

            await _nhatKyBUS.GhiNhatKyAsync(userId, $"Khởi tạo đề thi gốc: {tenDeThi}");
            TempData["Success"] = msg;
            return RedirectToAction("Details", new { id = deId });
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var deGoc = await _deThiBUS.LayChiTietDeThiGocAsync(id);
            if (deGoc == null) return NotFound();
            return View(deGoc);
        }

        [HttpPost]
        public async Task<IActionResult> KhoaDeGoc(int id)
        {
            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var (ok, msg) = await _deThiBUS.KhoaDeGocAsync(id);
            if (ok)
            {
                await _nhatKyBUS.GhiNhatKyAsync(userId, $"Khóa đề thi gốc #{id}");
                TempData["Success"] = msg;
            }
            return RedirectToAction("Details", new { id });
        }

        [HttpPost]
        public async Task<IActionResult> LuuTruDeThi(int id)
        {
            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var (ok, msg) = await _deThiBUS.LuuTruDeThiAsync(id);
            if (ok)
            {
                await _nhatKyBUS.GhiNhatKyAsync(userId, $"Chuyển đề thi gốc #{id} sang Lưu trữ lịch sử");
                TempData["Success"] = msg;
            }
            else TempData["Error"] = msg;

            return RedirectToAction("Details", new { id });
        }

        [HttpPost]
        public async Task<IActionResult> TronDe(int id, int soLuongMaDe = 4, int maDeBatDau = 101)
        {
            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var (ok, msg) = await _deThiBUS.TronDeThiAsync(id, soLuongMaDe, maDeBatDau);
            if (ok)
            {
                await _nhatKyBUS.GhiNhatKyAsync(userId, $"Trộn {soLuongMaDe} mã đề cho đề gốc #{id}");
                TempData["Success"] = msg;
            }
            else TempData["Error"] = msg;
            return RedirectToAction("Details", new { id });
        }

        [HttpPost]
        public async Task<IActionResult> XuatBanZip(int id, string? matKhauFile)
        {
            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var zipBytes = await _deThiBUS.XuatGoiDeThiZipAsync(id, matKhauFile);
            if (zipBytes == null) return NotFound();

            await _nhatKyBUS.GhiNhatKyAsync(userId, $"Xuất bản gói đề thi & đáp án ZIP #{id}");
            return File(zipBytes, "application/zip", $"GoiDeThi_DapAn_{id}_{DateTime.Now:yyyyMMdd}.zip");
        }

        [HttpGet]
        public async Task<IActionResult> BaoCaoKhaoThi()
        {
            var data = await _deThiBUS.ThongKeKhaoThiAsync();
            return View(data);
        }
    }
}
