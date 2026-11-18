using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DTO
{
    [Table("MonHoc")]
    public class MonHoc
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(20)]
        public string MaMonHoc { get; set; } = string.Empty;

        [Required, StringLength(150)]
        public string TenMonHoc { get; set; } = string.Empty;

        public int SoTinChi { get; set; } = 3;

        [StringLength(150)]
        public string? BoMonQuanLy { get; set; }

        public int? KhoaBoMonId { get; set; }
        [ForeignKey("KhoaBoMonId")]
        public KhoaBoMon? KhoaBoMon { get; set; }

        public ICollection<Chuong> Chuongs { get; set; } = new List<Chuong>();
    }

    [Table("PhanCongMonHoc")]
    public class PhanCongMonHoc
    {
        [Key]
        public int Id { get; set; }

        public int NguoiDungId { get; set; }
        public int MonHocId { get; set; }

        [Required, StringLength(30)]
        public string VaiTroMonHoc { get; set; } = "GiangVien";

        [ForeignKey("NguoiDungId")]
        public NguoiDung? NguoiDung { get; set; }

        [ForeignKey("MonHocId")]
        public MonHoc? MonHoc { get; set; }
    }

    [Table("Chuong")]
    public class Chuong
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(200)]
        public string TenChuong { get; set; } = string.Empty;

        public int ThuTuChuong { get; set; } = 1;

        public int MonHocId { get; set; }
        [ForeignKey("MonHocId")]
        public MonHoc? MonHoc { get; set; }
    }

    [Table("NhatKyHeThong")]
    public class NhatKyHeThong
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(255)]
        public string HanhDong { get; set; } = string.Empty;

        public string? ChiTiet { get; set; }

        public DateTime ThoiGian { get; set; } = DateTime.Now;

        public int NguoiDungId { get; set; }
        [ForeignKey("NguoiDungId")]
        public NguoiDung? NguoiDung { get; set; }
    }

    [Table("CauHinhHeThong")]
    public class CauHinhHeThong
    {
        [Key, StringLength(50)]
        public string MaThamSo { get; set; } = string.Empty;

        [Required, StringLength(255)]
        public string GiaTri { get; set; } = string.Empty;

        [StringLength(255)]
        public string? MoTa { get; set; }
    }
}
