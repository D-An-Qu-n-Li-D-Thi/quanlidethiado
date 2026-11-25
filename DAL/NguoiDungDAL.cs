using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using DTO;
using MySqlConnector;

namespace DAL
{
    public class NguoiDungDAL
    {
        public static NguoiDung MapFromDataRow(DataRow row)
        {
            var u = new NguoiDung
            {
                Id = DatabaseHelper.GetValue<int>(row, "Id"),
                MaNhanVien = DatabaseHelper.GetValue<string>(row, "MaNhanVien") ?? string.Empty,
                TenDangNhap = DatabaseHelper.GetValue<string>(row, "TenDangNhap") ?? string.Empty,
                MatKhauHash = DatabaseHelper.GetValue<string>(row, "MatKhauHash") ?? string.Empty,
                MaOTP = DatabaseHelper.GetValue<string>(row, "MaOTP"),
                HanSuDungOTP = DatabaseHelper.GetValue<DateTime?>(row, "HanSuDungOTP"),
                HoTen = DatabaseHelper.GetValue<string>(row, "HoTen") ?? string.Empty,
                Email = DatabaseHelper.GetValue<string>(row, "Email") ?? string.Empty,
                SoDienThoai = DatabaseHelper.GetValue<string>(row, "SoDienThoai"),
                BoMon = DatabaseHelper.GetValue<string>(row, "BoMon"),
                KhoaBoMonId = DatabaseHelper.GetValue<int?>(row, "KhoaBoMonId"),
                TrangThai = DatabaseHelper.GetValue<string>(row, "TrangThai") ?? "HoatDong",
                NgayTao = DatabaseHelper.GetValue<DateTime>(row, "NgayTao"),
                VaiTroId = DatabaseHelper.GetValue<int>(row, "VaiTroId")
            };

            if (row.Table.Columns.Contains("TenVaiTro") && !row.IsNull("TenVaiTro"))
            {
                u.VaiTro = new VaiTro
                {
                    Id = u.VaiTroId,
                    TenVaiTro = DatabaseHelper.GetValue<string>(row, "TenVaiTro") ?? string.Empty,
                    MoTa = DatabaseHelper.GetValue<string>(row, "VaiTroMoTa")
                };
            }

            if (u.KhoaBoMonId.HasValue && row.Table.Columns.Contains("TenBoMon") && !row.IsNull("TenBoMon"))
            {
                u.KhoaBoMon = new KhoaBoMon
                {
                    Id = u.KhoaBoMonId.Value,
                    MaBoMon = DatabaseHelper.GetValue<string>(row, "MaBoMon") ?? string.Empty,
                    TenBoMon = DatabaseHelper.GetValue<string>(row, "TenBoMon") ?? string.Empty,
                    KhoaTrucThuoc = DatabaseHelper.GetValue<string>(row, "KhoaTrucThuoc") ?? string.Empty
                };
            }

            return u;
        }

        public async Task<NguoiDung?> LayTheoTenDangNhapAsync(string tenDangNhap)
        {
            string sql = @"
                SELECT u.*, v.TenVaiTro, v.MoTa AS VaiTroMoTa, k.MaBoMon, k.TenBoMon, k.KhoaTrucThuoc
                FROM NguoiDung u
                LEFT JOIN VaiTro v ON u.VaiTroId = v.Id
                LEFT JOIN KhoaBoMon k ON u.KhoaBoMonId = k.Id
                WHERE u.TenDangNhap = @TenDangNhap
                LIMIT 1";

            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql,
                new MySqlParameter("@TenDangNhap", tenDangNhap));

            if (dt.Rows.Count == 0) return null;
            return MapFromDataRow(dt.Rows[0]);
        }

        public async Task<NguoiDung?> LayTheoEmailAsync(string email)
        {
            string sql = @"
                SELECT u.*, v.TenVaiTro, v.MoTa AS VaiTroMoTa, k.MaBoMon, k.TenBoMon, k.KhoaTrucThuoc
                FROM NguoiDung u
                LEFT JOIN VaiTro v ON u.VaiTroId = v.Id
                LEFT JOIN KhoaBoMon k ON u.KhoaBoMonId = k.Id
                WHERE u.Email = @Email
                LIMIT 1";

            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql,
                new MySqlParameter("@Email", email));

            if (dt.Rows.Count == 0) return null;
            return MapFromDataRow(dt.Rows[0]);
        }

        public async Task<NguoiDung?> LayTheoIdAsync(int id)
        {
            string sql = @"
                SELECT u.*, v.TenVaiTro, v.MoTa AS VaiTroMoTa, k.MaBoMon, k.TenBoMon, k.KhoaTrucThuoc
                FROM NguoiDung u
                LEFT JOIN VaiTro v ON u.VaiTroId = v.Id
                LEFT JOIN KhoaBoMon k ON u.KhoaBoMonId = k.Id
                WHERE u.Id = @Id
                LIMIT 1";

            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql,
                new MySqlParameter("@Id", id));

            if (dt.Rows.Count == 0) return null;
            return MapFromDataRow(dt.Rows[0]);
        }

        public async Task<List<NguoiDung>> LayTatCaAsync()
        {
            string sql = @"
                SELECT u.*, v.TenVaiTro, v.MoTa AS VaiTroMoTa, k.MaBoMon, k.TenBoMon, k.KhoaTrucThuoc
                FROM NguoiDung u
                LEFT JOIN VaiTro v ON u.VaiTroId = v.Id
                LEFT JOIN KhoaBoMon k ON u.KhoaBoMonId = k.Id
                ORDER BY u.Id DESC";

            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql);
            var list = new List<NguoiDung>();
            foreach (DataRow r in dt.Rows)
            {
                list.Add(MapFromDataRow(r));
            }
            return list;
        }

        public async Task<bool> KiemTraTonTaiAsync(string tenDangNhap, string email)
        {
            string sql = "SELECT COUNT(*) FROM NguoiDung WHERE TenDangNhap = @TenDangNhap OR Email = @Email";
            var obj = await DatabaseHelper.ExecuteScalarAsync(sql,
                new MySqlParameter("@TenDangNhap", tenDangNhap),
                new MySqlParameter("@Email", email));
            return Convert.ToInt64(obj ?? 0) > 0;
        }

        public async Task<int> ThemNguoiDungAsync(NguoiDung u)
        {
            string sql = @"
                INSERT INTO NguoiDung (MaNhanVien, TenDangNhap, MatKhauHash, MaOTP, HanSuDungOTP, HoTen, Email, SoDienThoai, BoMon, KhoaBoMonId, TrangThai, NgayTao, VaiTroId)
                VALUES (@MaNhanVien, @TenDangNhap, @MatKhauHash, @MaOTP, @HanSuDungOTP, @HoTen, @Email, @SoDienThoai, @BoMon, @KhoaBoMonId, @TrangThai, @NgayTao, @VaiTroId);
                SELECT LAST_INSERT_ID();";

            var obj = await DatabaseHelper.ExecuteScalarAsync(sql,
                new MySqlParameter("@MaNhanVien", u.MaNhanVien),
                new MySqlParameter("@TenDangNhap", u.TenDangNhap),
                new MySqlParameter("@MatKhauHash", u.MatKhauHash),
                new MySqlParameter("@MaOTP", DatabaseHelper.ToDbVal(u.MaOTP)),
                new MySqlParameter("@HanSuDungOTP", DatabaseHelper.ToDbVal(u.HanSuDungOTP)),
                new MySqlParameter("@HoTen", u.HoTen),
                new MySqlParameter("@Email", u.Email),
                new MySqlParameter("@SoDienThoai", DatabaseHelper.ToDbVal(u.SoDienThoai)),
                new MySqlParameter("@BoMon", DatabaseHelper.ToDbVal(u.BoMon)),
                new MySqlParameter("@KhoaBoMonId", DatabaseHelper.ToDbVal(u.KhoaBoMonId)),
                new MySqlParameter("@TrangThai", u.TrangThai),
                new MySqlParameter("@NgayTao", u.NgayTao),
                new MySqlParameter("@VaiTroId", u.VaiTroId));

            return Convert.ToInt32(obj);
        }

        public async Task<bool> CapNhatMatKhauAsync(int id, string matKhauHash)
        {
            string sql = "UPDATE NguoiDung SET MatKhauHash = @MatKhauHash, MaOTP = NULL, HanSuDungOTP = NULL WHERE Id = @Id";
            int rows = await DatabaseHelper.ExecuteNonQueryAsync(sql,
                new MySqlParameter("@MatKhauHash", matKhauHash),
                new MySqlParameter("@Id", id));
            return rows > 0;
        }

        public async Task<bool> CapNhatOTPAsync(int id, string? otp, DateTime? hanSuDung)
        {
            string sql = "UPDATE NguoiDung SET MaOTP = @MaOTP, HanSuDungOTP = @HanSuDungOTP WHERE Id = @Id";
            int rows = await DatabaseHelper.ExecuteNonQueryAsync(sql,
                new MySqlParameter("@MaOTP", DatabaseHelper.ToDbVal(otp)),
                new MySqlParameter("@HanSuDungOTP", DatabaseHelper.ToDbVal(hanSuDung)),
                new MySqlParameter("@Id", id));
            return rows > 0;
        }

        public async Task<bool> CapNhatThongTinAsync(int id, string hoTen, string? sdt, string? boMon, int? khoaBoMonId)
        {
            string sql = @"UPDATE NguoiDung 
                           SET HoTen = @HoTen, SoDienThoai = @SoDienThoai, BoMon = @BoMon, KhoaBoMonId = @KhoaBoMonId 
                           WHERE Id = @Id";
            int rows = await DatabaseHelper.ExecuteNonQueryAsync(sql,
                new MySqlParameter("@HoTen", hoTen),
                new MySqlParameter("@SoDienThoai", DatabaseHelper.ToDbVal(sdt)),
                new MySqlParameter("@BoMon", DatabaseHelper.ToDbVal(boMon)),
                new MySqlParameter("@KhoaBoMonId", DatabaseHelper.ToDbVal(khoaBoMonId)),
                new MySqlParameter("@Id", id));
            return rows > 0;
        }

        public async Task<bool> CapNhatEmailAsync(int id, string emailMoi)
        {
            string sql = "UPDATE NguoiDung SET Email = @Email WHERE Id = @Id";
            int rows = await DatabaseHelper.ExecuteNonQueryAsync(sql,
                new MySqlParameter("@Email", emailMoi),
                new MySqlParameter("@Id", id));
            return rows > 0;
        }

        public async Task<bool> CapNhatQuyenVaTrangThaiAsync(int userId, int vaiTroId, string trangThai, int? khoaBoMonId)
        {
            // Đồng bộ luôn cột BoMon (chuỗi) theo KhoaBoMonId để tránh sót tên bộ môn cũ
            string sql = @"UPDATE NguoiDung 
                           SET VaiTroId = @VaiTroId,
                               TrangThai = @TrangThai,
                               KhoaBoMonId = @KhoaBoMonId,
                               BoMon = CASE
                                   WHEN @KhoaBoMonId IS NULL THEN NULL
                                   ELSE (SELECT TenBoMon FROM KhoaBoMon WHERE Id = @KhoaBoMonId LIMIT 1)
                               END
                           WHERE Id = @Id";
            int rows = await DatabaseHelper.ExecuteNonQueryAsync(sql,
                new MySqlParameter("@VaiTroId", vaiTroId),
                new MySqlParameter("@TrangThai", trangThai),
                new MySqlParameter("@KhoaBoMonId", DatabaseHelper.ToDbVal(khoaBoMonId)),
                new MySqlParameter("@Id", userId));
            return rows > 0;
        }

        public async Task<List<VaiTro>> LayDanhSachVaiTroAsync()
        {
            string sql = "SELECT * FROM VaiTro ORDER BY Id";
            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql);
            var list = new List<VaiTro>();
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new VaiTro
                {
                    Id = DatabaseHelper.GetValue<int>(r, "Id"),
                    TenVaiTro = DatabaseHelper.GetValue<string>(r, "TenVaiTro") ?? string.Empty,
                    MoTa = DatabaseHelper.GetValue<string>(r, "MoTa")
                });
            }
            return list;
        }

        public async Task<VaiTro?> LayVaiTroTheoTenAsync(string tenVaiTro)
        {
            string sql = "SELECT * FROM VaiTro WHERE TenVaiTro = @TenVaiTro LIMIT 1";
            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql, new MySqlParameter("@TenVaiTro", tenVaiTro));
            if (dt.Rows.Count == 0) return null;
            var r = dt.Rows[0];
            return new VaiTro
            {
                Id = DatabaseHelper.GetValue<int>(r, "Id"),
                TenVaiTro = DatabaseHelper.GetValue<string>(r, "TenVaiTro") ?? string.Empty,
                MoTa = DatabaseHelper.GetValue<string>(r, "MoTa")
            };
        }

        public async Task<List<KhoaBoMon>> LayDanhSachKhoaBoMonAsync()
        {
            string sql = "SELECT * FROM KhoaBoMon ORDER BY TenBoMon";
            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql);
            var list = new List<KhoaBoMon>();
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new KhoaBoMon
                {
                    Id = DatabaseHelper.GetValue<int>(r, "Id"),
                    MaBoMon = DatabaseHelper.GetValue<string>(r, "MaBoMon") ?? string.Empty,
                    TenBoMon = DatabaseHelper.GetValue<string>(r, "TenBoMon") ?? string.Empty,
                    KhoaTrucThuoc = DatabaseHelper.GetValue<string>(r, "KhoaTrucThuoc") ?? string.Empty
                });
            }
            return list;
        }

        public async Task<KhoaBoMon?> LayKhoaBoMonTheoIdAsync(int id)
        {
            string sql = "SELECT * FROM KhoaBoMon WHERE Id = @Id LIMIT 1";
            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql, new MySqlParameter("@Id", id));
            if (dt.Rows.Count == 0) return null;
            var r = dt.Rows[0];
            return new KhoaBoMon
            {
                Id = DatabaseHelper.GetValue<int>(r, "Id"),
                MaBoMon = DatabaseHelper.GetValue<string>(r, "MaBoMon") ?? string.Empty,
                TenBoMon = DatabaseHelper.GetValue<string>(r, "TenBoMon") ?? string.Empty,
                KhoaTrucThuoc = DatabaseHelper.GetValue<string>(r, "KhoaTrucThuoc") ?? string.Empty
            };
        }

        public async Task<int> ThemKhoaBoMonAsync(KhoaBoMon kbm)
        {
            string sql = @"INSERT INTO KhoaBoMon (MaBoMon, TenBoMon, KhoaTrucThuoc) 
                           VALUES (@MaBoMon, @TenBoMon, @KhoaTrucThuoc); 
                           SELECT LAST_INSERT_ID();";
            var obj = await DatabaseHelper.ExecuteScalarAsync(sql,
                new MySqlParameter("@MaBoMon", kbm.MaBoMon),
                new MySqlParameter("@TenBoMon", kbm.TenBoMon),
                new MySqlParameter("@KhoaTrucThuoc", kbm.KhoaTrucThuoc));
            return Convert.ToInt32(obj);
        }

        public async Task<string> SinhMaNhanVienMoiAsync(string prefix, int excludeUserId = 0)
        {
            string sql = "SELECT MaNhanVien FROM NguoiDung WHERE MaNhanVien LIKE @Prefix AND Id != @ExcludeUserId";
            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql,
                new MySqlParameter("@Prefix", $"{prefix}%"),
                new MySqlParameter("@ExcludeUserId", excludeUserId));

            int maxIndex = 0;
            foreach (DataRow r in dt.Rows)
            {
                string ma = DatabaseHelper.GetValue<string>(r, "MaNhanVien") ?? string.Empty;
                string numPart = ma.Substring(prefix.Length);
                if (int.TryParse(numPart, out int parsed) && parsed > maxIndex)
                {
                    maxIndex = parsed;
                }
            }

            int nextIndex = maxIndex + 1;
            return $"{prefix}{nextIndex:D2}";
        }
    }
}
