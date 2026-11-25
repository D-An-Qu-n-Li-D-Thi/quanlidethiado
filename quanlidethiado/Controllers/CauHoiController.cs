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
    [PhanQuyen("GV", "TBM", "CBKT")]
    public class CauHoiController : Controller
    {
        private readonly ICauHoiBUS _cauHoiBUS;
        private readonly IDanhMucBUS _danhMucBUS;
        private readonly INguoiDungBUS _nguoiDungBUS;
        private readonly INhatKyBUS _nhatKyBUS;

        public CauHoiController(
            ICauHoiBUS cauHoiBUS,
            IDanhMucBUS danhMucBUS,
            INguoiDungBUS nguoiDungBUS,
            INhatKyBUS nhatKyBUS)
        {
            _cauHoiBUS = cauHoiBUS;
            _danhMucBUS = danhMucBUS;
            _nguoiDungBUS = nguoiDungBUS;
            _nhatKyBUS = nhatKyBUS;
        }

        private async Task<List<int>> LayMonHocDuocXemAsync(int userId, string vaiTro)
        {
            var user = await _nguoiDungBUS.LayTheoIdAsync(userId);
            if (user == null) return new List<int>();

            if (vaiTro == "TBM")
            {
                // Trưởng bộ môn: khi chuyển bộ môn chỉ liên quan đến các môn thuộc bộ môn hiện tại quản lý
                return await _danhMucBUS.LayMonHocQuanLyBoMonAsync(user);
            }

            if (vaiTro == "GV")
            {
                var monDuocGiao = await _danhMucBUS.LayMonHocIdsDuocPhanCongAsync(userId);
                var monDaSoan = await _cauHoiBUS.LayMonHocIdsDaSoanAsync(userId);
                return monDuocGiao.Union(monDaSoan).Distinct().ToList();
            }

            var tatCaMon = await _danhMucBUS.LayDanhSachMonHocAsync();
            return tatCaMon.Select(m => m.Id).ToList();
        }

        private async Task<List<int>> LayMonHocDuocThamDinhAsync(int userId)
        {
            var user = await _nguoiDungBUS.LayTheoIdAsync(userId);
            if (user == null) return new List<int>();
            return await _danhMucBUS.LayMonHocQuanLyBoMonAsync(user);
        }

        private async Task<List<int>> LayMonHocDuocSoanThaoAsync(int userId)
        {
            var user = await _nguoiDungBUS.LayTheoIdAsync(userId);
            if (user == null) return new List<int>();
            return await _danhMucBUS.LayMonHocDuocSoanThaoAsync(user);
        }

        [HttpGet]
        public async Task<IActionResult> Index(int? monHocId, int? chuongId, string? trangThai = null, string tab = "TracNghiem")
        {
            string vaiTro = HttpContext.Session.GetString("VaiTro") ?? "";
            int userId = HttpContext.Session.GetInt32("UserId") ?? 0;

            var tatCaMon = await _danhMucBUS.LayDanhSachMonHocAsync();
            var monIdsPhanCong = await LayMonHocDuocXemAsync(userId, vaiTro);

            ViewBag.DanhSachMonHoc = tatCaMon
                .Where(m => monIdsPhanCong.Contains(m.Id))
                .ToList();

            var dsChuong = new List<Chuong>();
            if (monHocId.HasValue && monHocId.Value > 0 && monIdsPhanCong.Contains(monHocId.Value))
            {
                dsChuong = await _danhMucBUS.LayDanhSachChuongTheoMonAsync(monHocId.Value);
            }
            else
            {
                foreach (var mId in monIdsPhanCong)
                {
                    dsChuong.AddRange(await _danhMucBUS.LayDanhSachChuongTheoMonAsync(mId));
                }
            }
            ViewBag.DanhSachChuong = dsChuong.OrderBy(c => c.ThuTuChuong).ToList();

            ViewBag.MonHocId = monHocId;
            ViewBag.ChuongId = chuongId;
            ViewBag.TrangThai = trangThai;
            ViewBag.ActiveTab = tab;

            var dsTnGoc = await _cauHoiBUS.LayDanhSachTracNghiemAsync(monHocId, chuongId);
            var dsTlGoc = await _cauHoiBUS.LayDanhSachTuLuanAsync(monHocId, chuongId);

            List<CauHoiTracNghiem> dsTn;
            List<CauHoiTuLuan> dsTl;

            if (vaiTro == "GV")
            {
                dsTn = dsTnGoc
                    .Where(c => ((c.Chuong != null && monIdsPhanCong.Contains(c.Chuong.MonHocId)) || c.NguoiTaoId == userId)
                             && (c.NguoiTaoId == userId || c.TrangThai == "DaDuyet"))
                    .ToList();
                dsTl = dsTlGoc
                    .Where(c => ((c.Chuong != null && monIdsPhanCong.Contains(c.Chuong.MonHocId)) || c.NguoiTaoId == userId)
                             && (c.NguoiTaoId == userId || c.TrangThai == "DaDuyet"))
                    .ToList();
            }
            else if (vaiTro == "TBM")
            {
                // TBM chỉ xem và quản lý câu hỏi thuộc các môn trong Bộ môn hiện tại (không dính bộ môn cũ)
                dsTn = dsTnGoc
                    .Where(c => c.Chuong != null && monIdsPhanCong.Contains(c.Chuong.MonHocId) && c.TrangThai != "Nhap")
                    .ToList();
                dsTl = dsTlGoc
                    .Where(c => c.Chuong != null && monIdsPhanCong.Contains(c.Chuong.MonHocId) && c.TrangThai != "Nhap")
                    .ToList();
            }
            else if (vaiTro == "CBKT")
            {
                dsTn = dsTnGoc.Where(c => c.TrangThai == "DaDuyet").ToList();
                dsTl = dsTlGoc.Where(c => c.TrangThai == "DaDuyet").ToList();
            }
            else
            {
                dsTn = dsTnGoc;
                dsTl = dsTlGoc;
            }

            if (!string.IsNullOrEmpty(trangThai))
            {
                dsTn = dsTn.Where(c => c.TrangThai == trangThai).ToList();
                dsTl = dsTl.Where(c => c.TrangThai == trangThai).ToList();
            }

            ViewBag.DanhSachTracNghiem = dsTn;
            ViewBag.DanhSachTuLuan = dsTl;

            var tuChoiIds = dsTn.Where(x => x.TrangThai == "TuChoi").Select(x => x.Id)
                .Concat(dsTl.Where(x => x.TrangThai == "TuChoi").Select(x => x.Id))
                .ToList();
            ViewBag.GopYMap = await _cauHoiBUS.LayMapGopYTuChoiAsync("CauHoi", tuChoiIds);

            var allCauHoiIds = dsTn.Select(x => x.Id).Concat(dsTl.Select(x => x.Id)).ToList();
            ViewBag.CauHoiDaSuDungIds = await _cauHoiBUS.LayCauHoiIdsDaSuDungAsync(allCauHoiIds);

            return View();
        }

        [HttpGet]
        [PhanQuyen("GV")]
        public async Task<IActionResult> TaoTracNghiem()
        {
            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var monIds = await LayMonHocDuocSoanThaoAsync(userId);
            var dsChuong = new List<Chuong>();
            foreach (var mId in monIds)
            {
                var mh = await _danhMucBUS.LayMonHocTheoIdAsync(mId);
                if (mh != null)
                {
                    foreach (var ch in mh.Chuongs)
                    {
                        ch.MonHoc = mh;
                        dsChuong.Add(ch);
                    }
                }
            }
            ViewBag.DanhSachChuong = dsChuong.OrderBy(c => c.MonHocId).ThenBy(c => c.ThuTuChuong).ToList();
            return View();
        }

        [HttpPost]
        [PhanQuyen("GV")]
        public async Task<IActionResult> TaoTracNghiem(int chuongId, string mucDo, string noiDung, string dapAnA, string dapAnB, string dapAnC, string dapAnD, int dapAnDung)
        {
            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var monIds = await LayMonHocDuocSoanThaoAsync(userId);
            var chuong = await _danhMucBUS.LayChuongTheoIdAsync(chuongId);

            if (chuong == null || !monIds.Contains(chuong.MonHocId))
            {
                ViewBag.Error = "Bạn chỉ có thể soạn thảo câu hỏi cho các môn học thuộc Khoa/Bộ môn được phân công, không thể soạn thảo câu hỏi của Khoa khác.";
                var dsChuong = new List<Chuong>();
                foreach (var mId in monIds)
                {
                    var mh = await _danhMucBUS.LayMonHocTheoIdAsync(mId);
                    if (mh != null) dsChuong.AddRange(mh.Chuongs);
                }
                ViewBag.DanhSachChuong = dsChuong;
                return View();
            }

            var cauHoi = new CauHoiTracNghiem
            {
                ChuongId = chuongId,
                MucDo = mucDo,
                NoiDung = noiDung ?? string.Empty,
                NguoiTaoId = userId,
                DapAnTracNghiems = new List<DapAnTracNghiem>
                {
                    new() { NoiDungDapAn = dapAnA ?? "", ThuTuMacDinh = 1, LaDapAnDung = dapAnDung == 1 },
                    new() { NoiDungDapAn = dapAnB ?? "", ThuTuMacDinh = 2, LaDapAnDung = dapAnDung == 2 },
                    new() { NoiDungDapAn = dapAnC ?? "", ThuTuMacDinh = 3, LaDapAnDung = dapAnDung == 3 },
                    new() { NoiDungDapAn = dapAnD ?? "", ThuTuMacDinh = 4, LaDapAnDung = dapAnDung == 4 }
                }
            };

            var (ok, msg) = await _cauHoiBUS.ThemMoiCauHoiAsync(cauHoi);
            if (!ok)
            {
                ViewBag.Error = msg;
                var dsChuong = new List<Chuong>();
                foreach (var mId in monIds)
                {
                    var mh = await _danhMucBUS.LayMonHocTheoIdAsync(mId);
                    if (mh != null) dsChuong.AddRange(mh.Chuongs);
                }
                ViewBag.DanhSachChuong = dsChuong;
                return View();
            }

            await _nhatKyBUS.GhiNhatKyAsync(userId, "Thêm câu hỏi trắc nghiệm mới");
            TempData["Success"] = msg;
            return RedirectToAction("Index", new { tab = "TracNghiem" });
        }

        [HttpGet]
        [PhanQuyen("GV")]
        public async Task<IActionResult> TaoTuLuan()
        {
            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var monIds = await LayMonHocDuocSoanThaoAsync(userId);
            var dsChuong = new List<Chuong>();
            foreach (var mId in monIds)
            {
                var mh = await _danhMucBUS.LayMonHocTheoIdAsync(mId);
                if (mh != null)
                {
                    foreach (var ch in mh.Chuongs)
                    {
                        ch.MonHoc = mh;
                        dsChuong.Add(ch);
                    }
                }
            }
            ViewBag.DanhSachChuong = dsChuong.OrderBy(c => c.MonHocId).ThenBy(c => c.ThuTuChuong).ToList();
            return View();
        }

        [HttpPost]
        [PhanQuyen("GV")]
        public async Task<IActionResult> TaoTuLuan(int chuongId, string mucDo, string noiDung, string huongDanCham, string? thangDiemChiTiet, decimal diemMacDinh, int soDongGoiY)
        {
            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var monIds = await LayMonHocDuocSoanThaoAsync(userId);
            var chuong = await _danhMucBUS.LayChuongTheoIdAsync(chuongId);

            if (chuong == null || !monIds.Contains(chuong.MonHocId))
            {
                ViewBag.Error = "Bạn chỉ có thể soạn thảo câu hỏi cho các môn học thuộc Khoa/Bộ môn được phân công, không thể soạn thảo câu hỏi của Khoa khác.";
                var dsChuong = new List<Chuong>();
                foreach (var mId in monIds)
                {
                    var mh = await _danhMucBUS.LayMonHocTheoIdAsync(mId);
                    if (mh != null) dsChuong.AddRange(mh.Chuongs);
                }
                ViewBag.DanhSachChuong = dsChuong;
                return View();
            }

            var cauHoi = new CauHoiTuLuan
            {
                ChuongId = chuongId,
                MucDo = mucDo,
                NoiDung = noiDung ?? string.Empty,
                NguoiTaoId = userId,
                DapAnTuLuan = new DapAnTuLuan
                {
                    HuongDanCham = huongDanCham ?? string.Empty,
                    ThangDiemChiTiet = thangDiemChiTiet,
                    DiemMacDinh = diemMacDinh,
                    SoDongGoiY = soDongGoiY
                }
            };

            var (ok, msg) = await _cauHoiBUS.ThemMoiCauHoiAsync(cauHoi);
            if (!ok)
            {
                ViewBag.Error = msg;
                var dsChuong = new List<Chuong>();
                foreach (var mId in monIds)
                {
                    var mh = await _danhMucBUS.LayMonHocTheoIdAsync(mId);
                    if (mh != null) dsChuong.AddRange(mh.Chuongs);
                }
                ViewBag.DanhSachChuong = dsChuong;
                return View();
            }

            await _nhatKyBUS.GhiNhatKyAsync(userId, "Thêm câu hỏi tự luận mới");
            TempData["Success"] = msg;
            return RedirectToAction("Index", new { tab = "TuLuan" });
        }

        [HttpGet]
        [PhanQuyen("GV")]
        public async Task<IActionResult> Sua(int id)
        {
            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var cauHoi = await _cauHoiBUS.LayTheoIdAsync(id);
            if (cauHoi == null || cauHoi.NguoiTaoId != userId || !cauHoi.CoTheChinhSua())
            {
                TempData["Error"] = "Câu hỏi không tồn tại, không thuộc quyền của bạn hoặc đã khóa chỉnh sửa.";
                return RedirectToAction("Index");
            }

            var monIds = await LayMonHocDuocSoanThaoAsync(userId);
            var dsChuong = new List<Chuong>();
            foreach (var mId in monIds)
            {
                var mh = await _danhMucBUS.LayMonHocTheoIdAsync(mId);
                if (mh != null)
                {
                    foreach (var ch in mh.Chuongs)
                    {
                        ch.MonHoc = mh;
                        dsChuong.Add(ch);
                    }
                }
            }
            ViewBag.DanhSachChuong = dsChuong;

            if (cauHoi is CauHoiTracNghiem tn) return View("SuaTracNghiem", tn);
            return View("SuaTuLuan", (CauHoiTuLuan)cauHoi);
        }

        [HttpPost]
        [PhanQuyen("GV")]
        public async Task<IActionResult> SuaTracNghiem(int id, int chuongId, string mucDo, string noiDung, string dapAnA, string dapAnB, string dapAnC, string dapAnD, int dapAnDung)
        {
            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var monIds = await LayMonHocDuocSoanThaoAsync(userId);
            var chuong = await _danhMucBUS.LayChuongTheoIdAsync(chuongId);
            if (chuong == null || !monIds.Contains(chuong.MonHocId))
            {
                TempData["Error"] = "Bạn chỉ có thể chọn môn học thuộc Khoa/Bộ môn được phân công, không thể chọn môn của Khoa khác.";
                return RedirectToAction("Index", new { tab = "TracNghiem" });
            }

            var (ok, msg) = await _cauHoiBUS.CapNhatTracNghiemAsync(id, userId, chuongId, mucDo, noiDung, new List<string> { dapAnA, dapAnB, dapAnC, dapAnD }, dapAnDung);
            if (ok) TempData["Success"] = msg;
            else TempData["Error"] = msg;
            return RedirectToAction("Index", new { tab = "TracNghiem" });
        }

        [HttpPost]
        [PhanQuyen("GV")]
        public async Task<IActionResult> SuaTuLuan(int id, int chuongId, string mucDo, string noiDung, string huongDanCham, string? thangDiemChiTiet, decimal diemMacDinh, int soDongGoiY)
        {
            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var monIds = await LayMonHocDuocSoanThaoAsync(userId);
            var chuong = await _danhMucBUS.LayChuongTheoIdAsync(chuongId);
            if (chuong == null || !monIds.Contains(chuong.MonHocId))
            {
                TempData["Error"] = "Bạn chỉ có thể chọn môn học thuộc Khoa/Bộ môn được phân công, không thể chọn môn của Khoa khác.";
                return RedirectToAction("Index", new { tab = "TuLuan" });
            }

            var (ok, msg) = await _cauHoiBUS.CapNhatTuLuanAsync(id, userId, chuongId, mucDo, noiDung, huongDanCham, thangDiemChiTiet, diemMacDinh, soDongGoiY);
            if (ok) TempData["Success"] = msg;
            else TempData["Error"] = msg;
            return RedirectToAction("Index", new { tab = "TuLuan" });
        }

        [HttpPost]
        [PhanQuyen("GV")]
        public async Task<IActionResult> Xoa(int id, string tab = "TracNghiem")
        {
            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var (ok, msg) = await _cauHoiBUS.XoaCauHoiAsync(id, userId);
            if (ok) TempData["Success"] = msg;
            else TempData["Error"] = msg;
            return RedirectToAction("Index", new { tab });
        }

        [HttpPost]
        [PhanQuyen("GV")]
        public async Task<IActionResult> GuiDuyet(int id, string tab = "TracNghiem")
        {
            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var cauHoi = await _cauHoiBUS.LayTheoIdAsync(id);
            if (cauHoi == null || cauHoi.NguoiTaoId != userId)
            {
                TempData["Error"] = "Bạn chỉ được gửi duyệt câu hỏi của chính mình.";
                return RedirectToAction("Index", new { tab });
            }

            var (ok, msg) = await _cauHoiBUS.GuiDuyetCauHoiAsync(id);
            if (ok) TempData["Success"] = msg;
            else TempData["Error"] = msg;
            return RedirectToAction("Index", new { tab });
        }

        [HttpPost]
        [PhanQuyen("GV")]
        public async Task<IActionResult> GuiDuyetHangLoat(List<int> ids, string tab = "TracNghiem")
        {
            if (ids == null || !ids.Any())
            {
                TempData["Error"] = "Vui lòng chọn ít nhất 1 câu hỏi để gửi duyệt hàng loạt.";
                return RedirectToAction("Index", new { tab });
            }

            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            int count = 0;
            foreach (var id in ids)
            {
                var ch = await _cauHoiBUS.LayTheoIdAsync(id);
                if (ch != null && ch.NguoiTaoId == userId && (ch.TrangThai == "Nhap" || ch.TrangThai == "TuChoi"))
                {
                    var (ok, _) = await _cauHoiBUS.GuiDuyetCauHoiAsync(id);
                    if (ok) count++;
                }
            }

            await _nhatKyBUS.GhiNhatKyAsync(userId, $"Gửi duyệt hàng loạt {count} câu hỏi");
            TempData["Success"] = $"Đã gửi duyệt thành công {count} câu hỏi lên Trưởng bộ môn.";
            return RedirectToAction("Index", new { tab });
        }

        [HttpPost]
        [PhanQuyen("GV")]
        public async Task<IActionResult> XoaHangLoat(List<int> ids, string tab = "TracNghiem")
        {
            if (ids == null || !ids.Any())
            {
                TempData["Error"] = "Vui lòng chọn ít nhất 1 câu hỏi để xóa hàng loạt.";
                return RedirectToAction("Index", new { tab });
            }

            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            int count = 0;
            int skipped = 0;

            foreach (var id in ids.Distinct())
            {
                var (ok, _) = await _cauHoiBUS.XoaCauHoiAsync(id, userId);
                if (ok) count++;
                else skipped++;
            }

            if (count > 0)
            {
                await _nhatKyBUS.GhiNhatKyAsync(userId, $"Xóa hàng loạt {count} câu hỏi chưa duyệt");
                TempData["Success"] = skipped > 0
                    ? $"Đã xóa thành công {count} câu hỏi (bỏ qua {skipped} câu không đủ điều kiện xóa)."
                    : $"Đã xóa thành công {count} câu hỏi khỏi ngân hàng.";
            }
            else
            {
                TempData["Error"] = "Không có câu hỏi nào được xóa (chỉ cho phép xóa câu hỏi Bản nháp hoặc Cần sửa do bạn soạn).";
            }

            return RedirectToAction("Index", new { tab });
        }

        [HttpPost]
        [PhanQuyen("TBM")]
        public async Task<IActionResult> ThamDinh(int id, bool chapNhan, string? ghiChu, string tab = "TracNghiem")
        {
            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var monIds = await LayMonHocDuocThamDinhAsync(userId);
            var cauHoi = await _cauHoiBUS.LayTheoIdAsync(id);

            if (cauHoi == null || cauHoi.Chuong == null || !monIds.Contains(cauHoi.Chuong.MonHocId))
            {
                TempData["Error"] = "Câu hỏi không thuộc bộ môn bạn phụ trách kiểm duyệt.";
                return RedirectToAction("Index", new { tab });
            }

            var (ok, msg) = await _cauHoiBUS.ThamDinhCauHoiAsync(id, chapNhan, userId, ghiChu);
            if (ok)
            {
                await _nhatKyBUS.GhiNhatKyAsync(userId, chapNhan ? $"Phê duyệt câu hỏi #{id}" : $"Từ chối câu hỏi #{id}", ghiChu);
                TempData["Success"] = msg;
            }
            else TempData["Error"] = msg;
            return RedirectToAction("Index", new { tab });
        }

        [HttpPost]
        [PhanQuyen("TBM")]
        public async Task<IActionResult> DuyetHangLoat(List<int> ids, string tab = "TracNghiem")
        {
            if (ids == null || !ids.Any())
            {
                TempData["Error"] = "Vui lòng chọn ít nhất 1 câu hỏi để phê duyệt hàng loạt.";
                return RedirectToAction("Index", new { tab });
            }

            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var monIds = await LayMonHocDuocThamDinhAsync(userId);

            int count = 0;
            int skippedSelf = 0;
            foreach (var id in ids)
            {
                var ch = await _cauHoiBUS.LayTheoIdAsync(id);
                if (ch != null && ch.TrangThai == "ChoDuyet" && ch.Chuong != null && monIds.Contains(ch.Chuong.MonHocId))
                {
                    if (ch.NguoiTaoId == userId)
                    {
                        skippedSelf++;
                        continue;
                    }
                    var (ok, _) = await _cauHoiBUS.ThamDinhCauHoiAsync(id, true, userId, "Phê duyệt hàng loạt");
                    if (ok) count++;
                }
            }

            await _nhatKyBUS.GhiNhatKyAsync(userId, $"Phê duyệt hàng loạt {count} cÃ¢u há»i vÃ o NgÃ¢n hÃ ng");
            TempData["Success"] = skippedSelf > 0
                ? $"Đã phê duyệt {count} câu hỏi đạt chuẩn (bỏ qua {skippedSelf} câu do chính bạn soạn để đảm bảo tính khách quan)."
                : $"Đã phê duyệt thành công {count} câu hỏi đạt chuẩn vào Ngân hàng chính thức.";
            return RedirectToAction("Index", new { tab });
        }

        [HttpPost]
        [PhanQuyen("GV")]
        public async Task<IActionResult> YeuCauMoKhoa(int id, string lyDo, string tab = "TracNghiem")
        {
            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var (ok, msg) = await _cauHoiBUS.YeuCauMoKhoaAsync(id, userId, lyDo);
            if (ok) TempData["Success"] = msg;
            else TempData["Error"] = msg;
            return RedirectToAction("Index", new { tab });
        }

        [HttpPost]
        [PhanQuyen("TBM")]
        public async Task<IActionResult> XuLyMoKhoa(int id, bool dongY, string tab = "TracNghiem")
        {
            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var monIds = await LayMonHocDuocThamDinhAsync(userId);
            var cauHoi = await _cauHoiBUS.LayTheoIdAsync(id);

            if (cauHoi == null || cauHoi.Chuong == null || !monIds.Contains(cauHoi.Chuong.MonHocId))
            {
                TempData["Error"] = "Câu hỏi không thuộc bộ môn bạn phụ trách.";
                return RedirectToAction("Index", new { tab });
            }

            var (ok, msg) = await _cauHoiBUS.XuLyMoKhoaAsync(id, dongY, userId);
            if (ok)
            {
                await _nhatKyBUS.GhiNhatKyAsync(userId, dongY ? $"Mở khóa câu hỏi #{id}" : $"Từ chối mở khóa câu hỏi #{id}");
                TempData["Success"] = msg;
            }
            else TempData["Error"] = msg;
            return RedirectToAction("Index", new { tab });
        }

        [HttpGet]
        [PhanQuyen("GV")]
        public async Task<IActionResult> Import()
        {
            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var monIds = await LayMonHocDuocSoanThaoAsync(userId);
            var dsChuong = new List<Chuong>();
            foreach (var mId in monIds)
            {
                var mh = await _danhMucBUS.LayMonHocTheoIdAsync(mId);
                if (mh != null)
                {
                    foreach (var ch in mh.Chuongs)
                    {
                        ch.MonHoc = mh;
                        dsChuong.Add(ch);
                    }
                }
            }
            ViewBag.DanhSachChuong = dsChuong;
            return View();
        }

        [HttpPost]
        [PhanQuyen("GV")]
        public async Task<IActionResult> Import(int chuongId, IFormFile? fileCsv)
        {
            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var monIds = await LayMonHocDuocSoanThaoAsync(userId);

            var dsChuong = new List<Chuong>();
            foreach (var mId in monIds)
            {
                var mh = await _danhMucBUS.LayMonHocTheoIdAsync(mId);
                if (mh != null) dsChuong.AddRange(mh.Chuongs);
            }
            ViewBag.DanhSachChuong = dsChuong;

            var chuong = await _danhMucBUS.LayChuongTheoIdAsync(chuongId);
            if (chuong == null || !monIds.Contains(chuong.MonHocId))
            {
                ViewBag.Error = "Bạn chỉ có thể nạp câu hỏi cho các môn học thuộc Khoa/Bộ môn được phân công, không thể nạp vào môn học của Khoa khác.";
                return View();
            }

            if (fileCsv == null || fileCsv.Length == 0)
            {
                ViewBag.Error = "Vui lòng chọn file CSV/Excel mẫu để tải lên.";
                return View();
            }

            using var stream = fileCsv.OpenReadStream();
            var (soCauThanhCong, dsLoi) = await _cauHoiBUS.ImportTuCsvAsync(stream, chuongId, userId);

            await _nhatKyBUS.GhiNhatKyAsync(userId, $"Import hàng loạt {soCauThanhCong} câu hỏi");
            ViewBag.KetQuaImport = $"Đã nhập thành công {soCauThanhCong} câu hỏi vào ngân hàng.";
            ViewBag.DanhSachLoi = dsLoi;
            return View();
        }

        [HttpGet]
        [PhanQuyen("GV")]
        public IActionResult TaiFileMau()
        {
            var sb = new StringBuilder();
            sb.AppendLine("LoaiCauHoi;MucDo;NoiDung;DapAnA;DapAnB;DapAnC;DapAnD;DapAnDung;HuongDanCham;ThangDiemChiTiet;DiemMacDinh;SoDongGoiY");
            sb.AppendLine("TracNghiem;De;Từ khóa nào dùng để khai báo hằng số trong C#?;const;readonly;static;var;1;;;;");
            sb.AppendLine("TuLuan;TB;Trình bày tính đa hình trong Lập trình hướng đối tượng.;;;;;Nêu khái niệm và 2 hình thức nạp chồng, ghi đè;Khái niệm: 1đ, Ví dụ: 1đ;2.0;8");
            var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
            return File(bytes, "text/csv", "Mau_Nhap_Cau_Hoi.csv");
        }

        [HttpGet]
        [PhanQuyen("GV")]
        public async Task<IActionResult> Export(int? monHocId, string? loaiCauHoi)
        {
            var bytes = await _cauHoiBUS.ExportRaCsvAsync(monHocId, loaiCauHoi);
            return File(bytes, "text/csv", $"NganHangCauHoi_{DateTime.Now:yyyyMMdd}.csv");
        }
    
        [HttpGet]
        [PhanQuyen("TBM")]
        public async Task<IActionResult> ThamDinhHangLoat(int? monHocId, int? chuongId, string loaiCauHoi = "TatCa")
        {
            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var monIds = await LayMonHocDuocThamDinhAsync(userId);
            var dsMonHoc = (await _danhMucBUS.LayDanhSachMonHocAsync())
                .Where(m => monIds.Contains(m.Id))
                .OrderBy(m => m.TenMonHoc)
                .ToList();

            ViewBag.DanhSachMonHoc = dsMonHoc;

            var dsChuong = new List<Chuong>();
            if (monHocId.HasValue && monHocId.Value > 0 && monIds.Contains(monHocId.Value))
            {
                dsChuong = await _danhMucBUS.LayDanhSachChuongTheoMonAsync(monHocId.Value);
            }
            else
            {
                foreach (var m in dsMonHoc)
                {
                    var chs = await _danhMucBUS.LayDanhSachChuongTheoMonAsync(m.Id);
                    dsChuong.AddRange(chs);
                }
            }
            ViewBag.DanhSachChuong = dsChuong;

            var tatCaTn = await _cauHoiBUS.LayDanhSachTracNghiemAsync(monHocId, chuongId);
            var tatCaTl = await _cauHoiBUS.LayDanhSachTuLuanAsync(monHocId, chuongId);

            var choDuyetTn = tatCaTn
                .Where(c => c.TrangThai == "ChoDuyet" && c.NguoiTaoId != userId && c.Chuong != null && monIds.Contains(c.Chuong.MonHocId))
                .ToList();

            var choDuyetTl = tatCaTl
                .Where(c => c.TrangThai == "ChoDuyet" && c.NguoiTaoId != userId && c.Chuong != null && monIds.Contains(c.Chuong.MonHocId))
                .ToList();

            ViewBag.MonHocId = monHocId;
            ViewBag.ChuongId = chuongId;
            ViewBag.LoaiCauHoi = loaiCauHoi;
            ViewBag.DanhSachTracNghiem = choDuyetTn;
            ViewBag.DanhSachTuLuan = choDuyetTl;
            ViewBag.TongSoChoDuyet = choDuyetTn.Count + choDuyetTl.Count;

            return View();
        }

        [HttpPost]
        [PhanQuyen("TBM")]
        public async Task<IActionResult> PheDuyetHangLoat(List<int> ids, int? monHocId, int? chuongId, string loaiCauHoi = "TatCa")
        {
            if (ids == null || !ids.Any())
            {
                TempData["Error"] = "Vui lòng tick chọn ít nhất 1 câu hỏi để phê duyệt.";
                return RedirectToAction(nameof(ThamDinhHangLoat), new { monHocId, chuongId, loaiCauHoi });
            }

            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var monIds = await LayMonHocDuocThamDinhAsync(userId);
            int count = 0;
            int skippedSelf = 0;

            foreach (var id in ids)
            {
                var ch = await _cauHoiBUS.LayTheoIdAsync(id);
                if (ch != null && ch.TrangThai == "ChoDuyet" && ch.Chuong != null && monIds.Contains(ch.Chuong.MonHocId))
                {
                    if (ch.NguoiTaoId == userId)
                    {
                        skippedSelf++;
                        continue;
                    }
                    var (ok, _) = await _cauHoiBUS.ThamDinhCauHoiAsync(id, true, userId, "Phê duyệt thẩm định hàng loạt");
                    if (ok) count++;
                }
            }

            await _nhatKyBUS.GhiNhatKyAsync(userId, $"Phê duyệt thẩm định hàng loạt {count} câu hỏi vào Ngân hàng");
            TempData["Success"] = skippedSelf > 0
                ? $"Đã phê duyệt {count} câu hỏi đạt chuẩn (bỏ qua {skippedSelf} câu do chính bạn soạn để đảm bảo tính khách quan)."
                : $"Đã phê duyệt thành công {count} câu hỏi đạt chuẩn vào Ngân hàng chính thức.";
            return RedirectToAction(nameof(ThamDinhHangLoat), new { monHocId, chuongId, loaiCauHoi });
        }

        [HttpPost]
        [PhanQuyen("TBM")]
        public async Task<IActionResult> TuChoiHangLoat(List<int> ids, string ghiChu, int? monHocId, int? chuongId, string loaiCauHoi = "TatCa")
        {
            if (ids == null || !ids.Any())
            {
                TempData["Error"] = "Vui lòng chọn ít nhất 1 câu hỏi để gửi phản hồi từ chối.";
                return RedirectToAction(nameof(ThamDinhHangLoat), new { monHocId, chuongId, loaiCauHoi });
            }

            string noiDungGopY = string.IsNullOrWhiteSpace(ghiChu) ? "Chưa đạt yêu cầu thẩm định chuyên môn. Vui lòng rà soát lại." : ghiChu.Trim();
            int userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var monIds = await LayMonHocDuocThamDinhAsync(userId);
            int count = 0;

            foreach (var id in ids)
            {
                var ch = await _cauHoiBUS.LayTheoIdAsync(id);
                if (ch != null && ch.TrangThai == "ChoDuyet" && ch.NguoiTaoId != userId && ch.Chuong != null && monIds.Contains(ch.Chuong.MonHocId))
                {
                    var (ok, _) = await _cauHoiBUS.ThamDinhCauHoiAsync(id, false, userId, noiDungGopY);
                    if (ok) count++;
                }
            }

            await _nhatKyBUS.GhiNhatKyAsync(userId, $"Từ chối thẩm định hàng loạt {count} câu hỏi", noiDungGopY);
            TempData["Success"] = $"Đã gửi phản hồi yêu cầu chỉnh sửa cho {count} câu hỏi.";
            return RedirectToAction(nameof(ThamDinhHangLoat), new { monHocId, chuongId, loaiCauHoi });
        }
    }
}

