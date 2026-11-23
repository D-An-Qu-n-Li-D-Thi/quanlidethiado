using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using BUS;
using DTO;
using quanlidethiado.Filters;

namespace quanlidethiado.Controllers
{
    [PhanQuyen("GV", "TBM")]
    public class MaTranController : Controller
    {
        private readonly IMaTranBUS _maTranBUS;
        private readonly IDanhMucBUS _danhMucBUS;
        private readonly INguoiDungBUS _nguoiDungBUS;
        private readonly INhatKyBUS _nhatKyBUS;
        private readonly ICauHoiBUS _cauHoiBUS;

        public MaTranController(
            IMaTranBUS maTranBUS,
            IDanhMucBUS danhMucBUS,
            INguoiDungBUS nguoiDungBUS,
            INhatKyBUS nhatKyBUS,
            ICauHoiBUS cauHoiBUS)
        {
            _maTranBUS = maTranBUS;
            _danhMucBUS = danhMucBUS;
            _nguoiDungBUS = nguoiDungBUS;
            _nhatKyBUS = nhatKyBUS;
            _cauHoiBUS = cauHoiBUS;
        }

        private async Task<List<int>> LayMonHocDuocPhanCongAsync(int userId)
        {
            var user = await _nguoiDungBUS.LayTheoIdAsync(userId);
            if (user == null) return new List<int>();

            var monDuocGiao = await _danhMucBUS.LayMonHocIdsDuocPhanCongAsync(userId);
            var tatCaMaTran = await _maTranBUS.LayDanhSachMaTranAsync();
            var monDaTaoMaTran = tatCaMaTran
                .Where(m => m.NguoiTaoId == userId)
                .Select(m => m.MonHocId)
                .Distinct()
                .ToList();

            var tatCaMon = await _danhMucBUS.LayDanhSachMonHocAsync();
            var monBoMon = new List<int>();
            if (user.VaiTro?.TenVaiTro == "TBM")
            {
                monBoMon = tatCaMon
                    .Where(m => (user.KhoaBoMonId.HasValue && m.KhoaBoMonId == user.KhoaBoMonId)
                             || (!string.IsNullOrEmpty(user.BoMon) && m.BoMonQuanLy == user.BoMon))
                    .Select(m => m.Id)
                    .ToList();
            }

            return monDuocGiao.Union(monDaTaoMaTran).Union(monBoMon).Distinct().ToList();
        }

        private async Task<List<int>> LayMonHocDuocSoanThaoAsync(int userId)
        {
            var user = await _nguoiDungBUS.LayTheoIdAsync(userId);
            if (user == null) return new List<int>();

            string? khoaCuaUser = user.KhoaBoMon?.KhoaTrucThuoc;
            int? boMonIdCuaUser = user.KhoaBoMonId;
            string? tenBoMonCuaUser = user.KhoaBoMon?.TenBoMon ?? user.BoMon;

            if (!boMonIdCuaUser.HasValue && string.IsNullOrEmpty(khoaCuaUser))
            {
                return await _danhMucBUS.LayMonHocIdsDuocPhanCongAsync(userId);
            }

            var tatCaMon = await _danhMucBUS.LayDanhSachMonHocAsync();

            var queryMonCuaBoMon = tatCaMon
                .Where(m => (boMonIdCuaUser.HasValue && m.KhoaBoMonId == boMonIdCuaUser.Value)
                         || (!string.IsNullOrEmpty(tenBoMonCuaUser) && m.BoMonQuanLy == tenBoMonCuaUser));

            var monDuocPhanCongIds = await _danhMucBUS.LayMonHocIdsDuocPhanCongAsync(userId);

            var queryMonPhanCongCungKhoa = tatCaMon
                .Where(m => monDuocPhanCongIds.Contains(m.Id)
                         && (m.KhoaBoMonId == boMonIdCuaUser
                             || (!string.IsNullOrEmpty(khoaCuaUser) && m.KhoaBoMon != null && m.KhoaBoMon.KhoaTrucThuoc == khoaCuaUser)));

            return queryMonCuaBoMon.Select(m => m.Id)
                .Union(queryMonPhanCongCungKhoa.Select(m => m.Id))
                .Distinct()
                .ToList();
        }

        [HttpGet]
        public async Task<IActionResult> Index(int? monHocId)
        {
            string vaiTro = HttpContext.Session.GetString("VaiTro") ?? "";
            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var monIds = await LayMonHocDuocPhanCongAsync(userId);

            var tatCaMon = await _danhMucBUS.LayDanhSachMonHocAsync();
            ViewBag.DanhSachMonHoc = tatCaMon.Where(m => monIds.Contains(m.Id)).ToList();

            var list = (await _maTranBUS.LayDanhSachMaTranAsync(monHocId))
                .Where(m => monIds.Contains(m.MonHocId) || m.NguoiTaoId == userId)
                .ToList();

            if (vaiTro == "TBM")
                list = list.Where(m => m.NguoiTaoId == userId || m.TrangThai != "Nhap").ToList();
            else if (vaiTro == "GV")
                list = list.Where(m => m.NguoiTaoId == userId || m.TrangThai == "DaDuyet").ToList();

            var gopYMap = new Dictionary<int, string>();
            foreach (var m in list.Where(x => x.TrangThai == "TuChoi"))
            {
                var ls = await _cauHoiBUS.LayLichSuDuyetAsync(m.Id);
                var latestFail = ls.FirstOrDefault(x => x.KetQua == "KhongDat");
                if (latestFail != null && !string.IsNullOrEmpty(latestFail.GhiChu))
                    gopYMap[m.Id] = latestFail.GhiChu;
            }
            ViewBag.GopYMap = gopYMap;

            return View(list);
        }

        [HttpGet]
        [PhanQuyen("GV")]
        public async Task<IActionResult> Create(int? monHocId)
        {
            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var monIds = await LayMonHocDuocSoanThaoAsync(userId);
            var tatCaMon = await _danhMucBUS.LayDanhSachMonHocAsync();
            var dsMon = tatCaMon.Where(m => monIds.Contains(m.Id)).ToList();

            int chonMonId = (monHocId.HasValue && monIds.Contains(monHocId.Value))
                ? monHocId.Value
                : (dsMon.FirstOrDefault()?.Id ?? 0);

            ViewBag.DanhSachMonHoc = dsMon;
            ViewBag.MonHocId = chonMonId;
            ViewBag.DanhSachChuong = await _danhMucBUS.LayDanhSachChuongTheoMonAsync(chonMonId);
            ViewBag.ThongKeCauHoi = await _cauHoiBUS.LayThongKeSoLuongCauHoiDaDuyetAsync(chonMonId);
            return View();
        }

        [HttpPost]
        [PhanQuyen("GV")]
        public async Task<IActionResult> Create(string tenMaTran, int monHocId, int thoiGianLamBai, decimal tongDiem, List<ChiTietMaTran> chiTiets)
        {
            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var monIds = await LayMonHocDuocSoanThaoAsync(userId);
            if (!monIds.Contains(monHocId))
            {
                TempData["Error"] = "Bạn chỉ có thể lập ma trận cho môn học thuộc Khoa/Bộ môn được phân công, không thể lập ma trận cho Khoa khác.";
                return RedirectToAction("Create");
            }

            var maTran = new MaTranDe
            {
                TenMaTran = tenMaTran,
                MonHocId = monHocId,
                ThoiGianLamBai = thoiGianLamBai,
                TongDiem = tongDiem,
                NguoiTaoId = userId
            };

            var (ok, msg) = await _maTranBUS.TaoMaTranAsync(maTran, chiTiets);
            if (!ok)
            {
                TempData["Error"] = msg;
                return RedirectToAction("Create", new { monHocId });
            }

            await _nhatKyBUS.GhiNhatKyAsync(userId, $"Lập ma trận đề thi: {tenMaTran}");
            TempData["Success"] = msg;
            return RedirectToAction("Index");
        }

        [HttpPost]
        [PhanQuyen("GV")]
        public async Task<IActionResult> GuiDuyet(int id)
        {
            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var (ok, msg) = await _maTranBUS.GuiDuyetMaTranAsync(id, userId);
            if (ok)
            {
                await _nhatKyBUS.GhiNhatKyAsync(userId, $"Gửi duyệt ma trận #{id}");
                TempData["Success"] = msg;
            }
            else TempData["Error"] = msg;
            return RedirectToAction("Index");
        }

        [HttpPost]
        [PhanQuyen("TBM")]
        public async Task<IActionResult> ThamDinh(int id, bool chapNhan, string? ghiChu)
        {
            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var monIds = await LayMonHocDuocPhanCongAsync(userId);
            var mt = await _maTranBUS.LayChiTietMaTranAsync(id);

            if (mt == null || !monIds.Contains(mt.MonHocId))
            {
                TempData["Error"] = "Ma trận đề không thuộc bộ môn bạn phụ trách kiểm duyệt.";
                return RedirectToAction("Index");
            }

            var (ok, msg) = await _maTranBUS.ThamDinhMaTranAsync(id, chapNhan, userId, ghiChu);
            if (ok)
            {
                await _nhatKyBUS.GhiNhatKyAsync(userId, chapNhan ? $"Duyệt ma trận #{id}" : $"Từ chối ma trận #{id}", ghiChu);
                TempData["Success"] = msg;
            }
            else TempData["Error"] = msg;
            return RedirectToAction("Index");
        }

        [HttpGet]
        [PhanQuyen("TBM")]
        public async Task<IActionResult> ThongKeTienDo(int? monHocId)
        {
            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var monIds = await LayMonHocDuocPhanCongAsync(userId);
            var tatCaMon = await _danhMucBUS.LayDanhSachMonHocAsync();
            if (!monIds.Any())
            {
                monIds = tatCaMon.Select(m => m.Id).ToList();
            }

            ViewBag.DanhSachMonHoc = tatCaMon.Where(m => monIds.Contains(m.Id)).ToList();
            ViewBag.MonHocId = monHocId;
            var data = await _maTranBUS.ThongKeTienDoGiangVienAsync(monIds, monHocId);
            return View(data);
        }
    
        [HttpGet]
        public async Task<IActionResult> XemCauHoiMaTran(int maTranId, int? chuongId = null, string? loaiCauHoi = null, string? mucDo = null)
        {
            var mt = await _maTranBUS.LayChiTietMaTranAsync(maTranId);
            if (mt == null) return NotFound("Không tìm thấy ma trận đề.");

            var dsTN = await _cauHoiBUS.LayDanhSachTracNghiemAsync(mt.MonHocId, chuongId);
            var dsTL = await _cauHoiBUS.LayDanhSachTuLuanAsync(mt.MonHocId, chuongId);

            if (!string.IsNullOrEmpty(loaiCauHoi))
            {
                if (loaiCauHoi == "TracNghiem") dsTL.Clear();
                else if (loaiCauHoi == "TuLuan") dsTN.Clear();
            }

            if (!string.IsNullOrEmpty(mucDo))
            {
                dsTN = dsTN.Where(c => c.MucDo == mucDo).ToList();
                dsTL = dsTL.Where(c => c.MucDo == mucDo).ToList();
            }

            ViewBag.MaTran = mt;
            ViewBag.ChuongId = chuongId;
            ViewBag.LoaiCauHoi = loaiCauHoi;
            ViewBag.MucDo = mucDo;
            ViewBag.DsTracNghiem = dsTN;
            ViewBag.DsTuLuan = dsTL;

            var dsChuong = await _danhMucBUS.LayDanhSachChuongTheoMonAsync(mt.MonHocId);
            ViewBag.DanhSachChuong = dsChuong;

            return PartialView("_DanhSachCauHoiMaTranPartial");
        }
    }
}


