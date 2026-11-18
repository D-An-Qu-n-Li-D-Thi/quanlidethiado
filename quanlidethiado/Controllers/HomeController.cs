using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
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

        public HomeController(ICauHoiBUS cauHoiBUS, IMaTranBUS maTranBUS, IDeThiBUS deThiBUS)
        {
            _cauHoiBUS = cauHoiBUS;
            _maTranBUS = maTranBUS;
            _deThiBUS = deThiBUS;
        }

        public async Task<IActionResult> Index()
        {
            var vaiTro = HttpContext.Session.GetString("VaiTro");
            if (string.IsNullOrEmpty(vaiTro))
            {
                return RedirectToAction("Login", "Account");
            }

            var dsTn = await _cauHoiBUS.LayDanhSachTracNghiemAsync();
            var dsTl = await _cauHoiBUS.LayDanhSachTuLuanAsync();
            var dsMt = await _maTranBUS.LayDanhSachMaTranAsync();
            var dsDe = await _deThiBUS.LayDanhSachDeThiGocAsync();

            ViewBag.TongCauTN = dsTn.Count;
            ViewBag.TongCauTL = dsTl.Count;
            ViewBag.TongMaTran = dsMt.Count;
            ViewBag.TongDeThi = dsDe.Count;
            ViewBag.ChoDuyetCauHoi = dsTn.Count(c => c.TrangThai == "ChoDuyet") + dsTl.Count(c => c.TrangThai == "ChoDuyet");
            ViewBag.ChoDuyetMaTran = dsMt.Count(m => m.TrangThai == "ChoDuyet");

            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
