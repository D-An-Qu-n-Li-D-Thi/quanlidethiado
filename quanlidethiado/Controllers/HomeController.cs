using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using BUS;
using DTO;
using quanlidethiado.Models;

namespace quanlidethiado.Controllers
{
    public class HomeController : Controller
    {
        private readonly ICauHoiBUS _cauHoiBUS;
        private readonly IMaTranBUS _maTranBUS;
        private readonly IDeThiBUS _deThiBUS;
        private readonly INguoiDungBUS _nguoiDungBUS;
        private readonly IDanhMucBUS _danhMucBUS;

        public HomeController(
            ICauHoiBUS cauHoiBUS,
            IMaTranBUS maTranBUS,
            IDeThiBUS deThiBUS,
            INguoiDungBUS nguoiDungBUS,
            IDanhMucBUS danhMucBUS)
        {
            _cauHoiBUS = cauHoiBUS;
            _maTranBUS = maTranBUS;
            _deThiBUS = deThiBUS;
            _nguoiDungBUS = nguoiDungBUS;
            _danhMucBUS = danhMucBUS;
        }

        public async Task<IActionResult> Index()
        {
            var vaiTro = HttpContext.Session.GetString("VaiTro");
            if (string.IsNullOrEmpty(vaiTro))
            {
                return RedirectToAction("Login", "Account");
            }

            int userId = HttpContext.Session.GetInt32("UserId") ?? 0;
            var user = userId > 0 ? await _nguoiDungBUS.LayTheoIdAsync(userId) : null;

            var dsTn = await _cauHoiBUS.LayDanhSachTracNghiemAsync();
            var dsTl = await _cauHoiBUS.LayDanhSachTuLuanAsync();
            var dsMt = await _maTranBUS.LayDanhSachMaTranAsync();
            var dsDe = await _deThiBUS.LayDanhSachDeThiGocAsync();

            if (vaiTro == "TBM" && user != null)
            {
                // Trưởng bộ môn: Chỉ xem thống kê và câu hỏi/ma trận cần duyệt thuộc Bộ môn hiện tại quản lý
                var monBoMonIds = await _danhMucBUS.LayMonHocQuanLyBoMonAsync(user);

                ViewBag.TongCauTN = dsTn.Count(c => c.TrangThai != "Nhap" && c.Chuong != null && monBoMonIds.Contains(c.Chuong.MonHocId));
                ViewBag.TongCauTL = dsTl.Count(c => c.TrangThai != "Nhap" && c.Chuong != null && monBoMonIds.Contains(c.Chuong.MonHocId));
                ViewBag.TongMaTran = dsMt.Count(m => m.TrangThai != "Nhap" && monBoMonIds.Contains(m.MonHocId));
                ViewBag.TongDeThi = dsDe.Count(d => monBoMonIds.Contains(d.MonHocId));

                // Số lượng chờ duyệt CHỈ tính trong phạm vi Bộ môn hiện tại và do giảng viên khác soạn
                ViewBag.ChoDuyetCauHoi = dsTn.Count(c => c.TrangThai == "ChoDuyet" && c.NguoiTaoId != userId && c.Chuong != null && monBoMonIds.Contains(c.Chuong.MonHocId))
                                       + dsTl.Count(c => c.TrangThai == "ChoDuyet" && c.NguoiTaoId != userId && c.Chuong != null && monBoMonIds.Contains(c.Chuong.MonHocId));
                ViewBag.ChoDuyetMaTran = dsMt.Count(m => m.TrangThai == "ChoDuyet" && m.NguoiTaoId != userId && monBoMonIds.Contains(m.MonHocId));
            }
            else if (vaiTro == "GV" && user != null)
            {
                var monDuocGiao = await _danhMucBUS.LayMonHocIdsDuocPhanCongAsync(userId);
                var monDaSoan = await _cauHoiBUS.LayMonHocIdsDaSoanAsync(userId);
                var monDuocXem = monDuocGiao.Union(monDaSoan).ToList();

                ViewBag.TongCauTN = dsTn.Count(c => c.NguoiTaoId == userId || (c.TrangThai == "DaDuyet" && c.Chuong != null && monDuocXem.Contains(c.Chuong.MonHocId)));
                ViewBag.TongCauTL = dsTl.Count(c => c.NguoiTaoId == userId || (c.TrangThai == "DaDuyet" && c.Chuong != null && monDuocXem.Contains(c.Chuong.MonHocId)));
                ViewBag.TongMaTran = dsMt.Count(m => m.NguoiTaoId == userId || (m.TrangThai == "DaDuyet" && monDuocXem.Contains(m.MonHocId)));
                ViewBag.TongDeThi = dsDe.Count(d => monDuocGiao.Contains(d.MonHocId));

                ViewBag.ChoDuyetCauHoi = 0;
                ViewBag.ChoDuyetMaTran = 0;
            }
            else
            {
                // Cán bộ khảo thí / Quản trị viên: Quản lý toàn trường
                ViewBag.TongCauTN = dsTn.Count;
                ViewBag.TongCauTL = dsTl.Count;
                ViewBag.TongMaTran = dsMt.Count;
                ViewBag.TongDeThi = dsDe.Count;
                ViewBag.ChoDuyetCauHoi = dsTn.Count(c => c.TrangThai == "ChoDuyet") + dsTl.Count(c => c.TrangThai == "ChoDuyet");
                ViewBag.ChoDuyetMaTran = dsMt.Count(m => m.TrangThai == "ChoDuyet");
            }

            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
