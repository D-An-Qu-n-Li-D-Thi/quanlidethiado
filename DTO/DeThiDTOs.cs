using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DTO
{
    [Table("MaTranDe")]
    public class MaTranDe
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(200)]
        public string TenMaTran { get; set; } = string.Empty;

        [Required, StringLength(20)]
        public string HinhThucThi { get; set; } = "HonHop";

        public int TongSoCau { get; set; }
        public int ThoiGianLamBai { get; set; } = 60;

        [Column(TypeName = "decimal(5,2)")]
        public decimal TongDiem { get; set; } = 10.00m;

        [Column(TypeName = "decimal(5,2)")]
        public decimal TongDiemTracNghiem { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal TongDiemTuLuan { get; set; }

        [Required, StringLength(30)]
        public string TrangThai { get; set; } = "Nhap";

        public DateTime NgayTao { get; set; } = DateTime.Now;

        public int MonHocId { get; set; }
        [ForeignKey("MonHocId")]
        public MonHoc? MonHoc { get; set; }

        public int NguoiTaoId { get; set; }
        [ForeignKey("NguoiTaoId")]
        public NguoiDung? NguoiTao { get; set; }

        public ICollection<ChiTietMaTran> ChiTietMaTrans { get; set; } = new List<ChiTietMaTran>();
    }

    [Table("ChiTietMaTran")]
    public class ChiTietMaTran
    {
        [Key]
        public int Id { get; set; }

        public int MaTranId { get; set; }
        public int ChuongId { get; set; }

        [Required, StringLength(20)]
        public string LoaiCauHoi { get; set; } = "TracNghiem";

        [Required, StringLength(20)]
        public string MucDo { get; set; } = "De";

        public int SoLuongCau { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal DiemMoiCau { get; set; }

        [ForeignKey("MaTranId")]
        public MaTranDe? MaTranDe { get; set; }

        [ForeignKey("ChuongId")]
        public Chuong? Chuong { get; set; }
    }

    [Table("LichSuKiemDuyet")]
    public class LichSuKiemDuyet
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(20)]
        public string LoaiDoiTuong { get; set; } = string.Empty;

        public int DoiTuongId { get; set; }

        [Required, StringLength(30)]
        public string KetQua { get; set; } = string.Empty;

        public string? GhiChu { get; set; }
        public DateTime ThoiGian { get; set; } = DateTime.Now;

        public int NguoiDuyetId { get; set; }
        [ForeignKey("NguoiDuyetId")]
        public NguoiDung? NguoiDuyet { get; set; }
    }

    [Table("DotThi")]
    public class DotThi
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(30)]
        public string MaDotThi { get; set; } = string.Empty;

        [Required, StringLength(200)]
        public string TenDotThi { get; set; } = string.Empty;

        [Required, StringLength(20)]
        public string NamHoc { get; set; } = string.Empty;

        [Required, StringLength(20)]
        public string HocKy { get; set; } = string.Empty;

        public DateTime NgayBatDau { get; set; }
        public DateTime NgayKetThuc { get; set; }

        [Required, StringLength(30)]
        public string TrangThai { get; set; } = "DangMo";

        public int CanBoPhuTrachId { get; set; }
        [ForeignKey("CanBoPhuTrachId")]
        public NguoiDung? CanBoPhuTrach { get; set; }
    }

    [Table("DeThiGoc")]
    public class DeThiGoc
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(50)]
        public string MaDeGoc { get; set; } = string.Empty;

        [Required, StringLength(200)]
        public string TenDeThi { get; set; } = string.Empty;

        [StringLength(50)]
        public string? HocKy { get; set; }

        [Required, StringLength(20)]
        public string HinhThucThi { get; set; } = "HonHop";

        public int ThoiGianLamBai { get; set; } = 60;

        [Column(TypeName = "decimal(5,2)")]
        public decimal TongDiem { get; set; } = 10.00m;

        [Required, StringLength(30)]
        public string TrangThai { get; set; } = "BanThao";

        [StringLength(100)]
        public string? MatKhauFile { get; set; }

        public DateTime? NgayXuatBan { get; set; }

        public DateTime NgayTao { get; set; } = DateTime.Now;

        public int? MaTranId { get; set; }
        [ForeignKey("MaTranId")]
        public MaTranDe? MaTranDe { get; set; }

        public int MonHocId { get; set; }
        [ForeignKey("MonHocId")]
        public MonHoc? MonHoc { get; set; }

        public int? DotThiId { get; set; }
        [ForeignKey("DotThiId")]
        public DotThi? DotThi { get; set; }

        public int NguoiTaoId { get; set; }
        [ForeignKey("NguoiTaoId")]
        public NguoiDung? NguoiTao { get; set; }

        public ICollection<ChiTietDeThiGoc> ChiTietDeThiGocs { get; set; } = new List<ChiTietDeThiGoc>();
        public ICollection<MaDePhu> MaDePhus { get; set; } = new List<MaDePhu>();
    }

    [Table("ChiTietDeThiGoc")]
    public class ChiTietDeThiGoc
    {
        [Key]
        public int Id { get; set; }

        public int DeThiGocId { get; set; }
        public int CauHoiId { get; set; }

        [Required, StringLength(20)]
        public string PhanThi { get; set; } = "TracNghiem";

        public int ThuTuCauHoi { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal DiemCauHoi { get; set; }

        [ForeignKey("DeThiGocId")]
        public DeThiGoc? DeThiGoc { get; set; }

        [ForeignKey("CauHoiId")]
        public CauHoi? CauHoi { get; set; }
    }

    [Table("MaDePhu")]
    public class MaDePhu
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(20)]
        public string MaDe { get; set; } = string.Empty;

        public DateTime NgayTao { get; set; } = DateTime.Now;

        public int DeThiGocId { get; set; }
        [ForeignKey("DeThiGocId")]
        public DeThiGoc? DeThiGoc { get; set; }

        public ICollection<ChiTietDeThi> ChiTietDeThis { get; set; } = new List<ChiTietDeThi>();
    }

    [Table("ChiTietDeThi")]
    public class ChiTietDeThi
    {
        [Key]
        public int Id { get; set; }

        public int MaDePhuId { get; set; }
        public int CauHoiId { get; set; }

        [Required, StringLength(20)]
        public string PhanThi { get; set; } = "TracNghiem";

        public int ThuTuCauHoi { get; set; }

        [StringLength(20)]
        public string? ThuTuDapAn { get; set; }

        [StringLength(5)]
        public string? DapAnDungSauTron { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal DiemCauHoi { get; set; }

        [ForeignKey("MaDePhuId")]
        public MaDePhu? MaDePhu { get; set; }

        [ForeignKey("CauHoiId")]
        public CauHoi? CauHoi { get; set; }
    }

    public class ThongKeGiangVienDto
    {
        public string HoTen { get; set; } = string.Empty;
        public string MaNhanVien { get; set; } = string.Empty;
        public int TongCauTao { get; set; }
        public int DaDuyet { get; set; }
        public int ChoDuyet { get; set; }
        public int TuChoi { get; set; }
    }

    public class BaoCaoKhaoThiDto
    {
        public string TenMonHoc { get; set; } = string.Empty;
        public int TongCauDaDuyet { get; set; }
        public int SoCauTracNghiem { get; set; }
        public int SoCauTuLuan { get; set; }
        public int SoCauDaSuDung { get; set; }
        public int SoDeThiDaTao { get; set; }
    }
}
