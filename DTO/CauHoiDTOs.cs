using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;

namespace DTO
{
    [Table("CauHoi")]
    public abstract class CauHoi
    {
        protected CauHoi(string loaiCauHoi)
        {
            LoaiCauHoi = loaiCauHoi;
        }

        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Nội dung câu hỏi không được để trống")]
        public string NoiDung { get; set; } = string.Empty;

        [StringLength(255)]
        public string? HinhAnh { get; set; }

        [Required, StringLength(20)]
        public string LoaiCauHoi { get; set; }

        [Required, StringLength(20)]
        public string MucDo { get; set; } = "De";

        [Required, StringLength(30)]
        public string TrangThai { get; set; } = "Nhap";

        public string? LyDoMoKhoa { get; set; }

        public DateTime NgayTao { get; set; } = DateTime.Now;
        public DateTime? NgayCapNhat { get; set; }

        public int ChuongId { get; set; }
        [ForeignKey("ChuongId")]
        public Chuong? Chuong { get; set; }

        public int NguoiTaoId { get; set; }
        [ForeignKey("NguoiTaoId")]
        public NguoiDung? NguoiTao { get; set; }

        public bool CoTheChinhSua() => TrangThai == "Nhap" || TrangThai == "TuChoi";

        public void DanhDauCapNhat()
        {
            if (!CoTheChinhSua())
                throw new InvalidOperationException("Câu hỏi đang chờ duyệt hoặc đã duyệt, không thể chỉnh sửa trực tiếp.");
            NgayCapNhat = DateTime.Now;
        }

        public void GuiKiemDuyet()
        {
            var (hopLe, loi) = KiemTraHopLe();
            if (!hopLe)
                throw new InvalidOperationException($"Câu hỏi chưa đủ điều kiện gửi duyệt: {loi}");
            TrangThai = "ChoDuyet";
            NgayCapNhat = DateTime.Now;
        }

        public void PheDuyet()
        {
            if (TrangThai != "ChoDuyet")
                throw new InvalidOperationException("Chỉ có thể duyệt câu hỏi đang ở trạng thái Chờ duyệt.");
            TrangThai = "DaDuyet";
            NgayCapNhat = DateTime.Now;
        }

        public void TuChoi()
        {
            if (TrangThai != "ChoDuyet")
                throw new InvalidOperationException("Chỉ có thể từ chối câu hỏi đang ở trạng thái Chờ duyệt.");
            TrangThai = "TuChoi";
            NgayCapNhat = DateTime.Now;
        }

        public void YeuCauMoKhoa(string lyDo)
        {
            if (TrangThai != "DaDuyet")
                throw new InvalidOperationException("Chỉ câu hỏi đã duyệt mới cần gửi yêu cầu mở khóa.");
            if (string.IsNullOrWhiteSpace(lyDo))
                throw new InvalidOperationException("Vui lòng nhập lý do xin mở khóa câu hỏi.");
            LyDoMoKhoa = lyDo;
            TrangThai = "YeuCauMoKhoa";
            NgayCapNhat = DateTime.Now;
        }

        public void XuLyMoKhoa(bool dongY)
        {
            if (TrangThai != "YeuCauMoKhoa")
                throw new InvalidOperationException("Câu hỏi không ở trạng thái yêu cầu mở khóa.");
            TrangThai = dongY ? "Nhap" : "DaDuyet";
            LyDoMoKhoa = null;
            NgayCapNhat = DateTime.Now;
        }

        public abstract (bool HopLe, string ThongBaoLoi) KiemTraHopLe();
        public abstract decimal LayDiemMacDinh();
        public abstract string TomTatDapAn();
    }

    public class CauHoiTracNghiem : CauHoi
    {
        public CauHoiTracNghiem() : base("TracNghiem")
        {
        }

        public ICollection<DapAnTracNghiem> DapAnTracNghiems { get; set; } = new List<DapAnTracNghiem>();

        public override (bool HopLe, string ThongBaoLoi) KiemTraHopLe()
        {
            if (string.IsNullOrWhiteSpace(NoiDung))
                return (false, "Thiếu nội dung câu hỏi trắc nghiệm.");

            if (DapAnTracNghiems == null || DapAnTracNghiems.Count < 2)
                return (false, "Câu hỏi trắc nghiệm phải có ít nhất 2 phương án trả lời.");

            if (DapAnTracNghiems.Any(d => string.IsNullOrWhiteSpace(d.NoiDungDapAn)))
                return (false, "Không được để trống nội dung của bất kỳ phương án nào.");

            int soDapAnDung = DapAnTracNghiems.Count(d => d.LaDapAnDung);
            if (soDapAnDung != 1)
                return (false, "Câu hỏi trắc nghiệm phải có duy nhất 1 đáp án đúng.");

            return (true, string.Empty);
        }

        public override decimal LayDiemMacDinh() => 0.25m;

        public override string TomTatDapAn()
        {
            var dapAnDung = DapAnTracNghiems.FirstOrDefault(d => d.LaDapAnDung);
            if (dapAnDung == null) return "Chưa có đáp án đúng";
            char kyTu = (char)('A' + dapAnDung.ThuTuMacDinh - 1);
            return $"Đáp án {kyTu}: {dapAnDung.NoiDungDapAn}";
        }
    }

    public class CauHoiTuLuan : CauHoi
    {
        public CauHoiTuLuan() : base("TuLuan")
        {
        }

        public DapAnTuLuan? DapAnTuLuan { get; set; }

        public override (bool HopLe, string ThongBaoLoi) KiemTraHopLe()
        {
            if (string.IsNullOrWhiteSpace(NoiDung))
                return (false, "Thiếu nội dung đề bài tự luận.");

            if (DapAnTuLuan == null || string.IsNullOrWhiteSpace(DapAnTuLuan.HuongDanCham))
                return (false, "Câu hỏi tự luận bắt buộc phải có hướng dẫn chấm / đáp án chuẩn.");

            if (DapAnTuLuan.DiemMacDinh <= 0)
                return (false, "Điểm mặc định của câu tự luận phải lớn hơn 0.");

            return (true, string.Empty);
        }

        public override decimal LayDiemMacDinh() => DapAnTuLuan?.DiemMacDinh ?? 2.00m;

        public override string TomTatDapAn()
        {
            return DapAnTuLuan != null
                ? $"({DapAnTuLuan.DiemMacDinh} điểm) {DapAnTuLuan.HuongDanCham}"
                : "Chưa có hướng dẫn chấm";
        }
    }

    [Table("DapAnTracNghiem")]
    public class DapAnTracNghiem
    {
        [Key]
        public int Id { get; set; }

        public int CauHoiId { get; set; }

        [Required]
        public string NoiDungDapAn { get; set; } = string.Empty;

        public bool LaDapAnDung { get; set; }
        public int ThuTuMacDinh { get; set; } = 1;

        [ForeignKey("CauHoiId")]
        public CauHoiTracNghiem? CauHoiTracNghiem { get; set; }
    }

    [Table("DapAnTuLuan")]
    public class DapAnTuLuan
    {
        [Key]
        public int CauHoiId { get; set; }

        [Required]
        public string HuongDanCham { get; set; } = string.Empty;

        public string? ThangDiemChiTiet { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal DiemMacDinh { get; set; } = 2.00m;

        public int SoDongGoiY { get; set; } = 8;

        [ForeignKey("CauHoiId")]
        public CauHoiTuLuan? CauHoiTuLuan { get; set; }
    }
}
