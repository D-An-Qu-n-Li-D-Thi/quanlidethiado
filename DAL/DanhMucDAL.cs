using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using DTO;
using MySqlConnector;

namespace DAL
{
    public class DanhMucDAL
    {
        public static MonHoc MapMonHoc(DataRow row)
        {
            var mh = new MonHoc
            {
                Id = DatabaseHelper.GetValue<int>(row, "Id"),
                MaMonHoc = DatabaseHelper.GetValue<string>(row, "MaMonHoc") ?? string.Empty,
                TenMonHoc = DatabaseHelper.GetValue<string>(row, "TenMonHoc") ?? string.Empty,
                SoTinChi = DatabaseHelper.GetValue<int>(row, "SoTinChi"),
                BoMonQuanLy = DatabaseHelper.GetValue<string>(row, "BoMonQuanLy"),
                KhoaBoMonId = DatabaseHelper.GetValue<int?>(row, "KhoaBoMonId")
            };

            if (mh.KhoaBoMonId.HasValue && row.Table.Columns.Contains("TenBoMon") && !row.IsNull("TenBoMon"))
            {
                mh.KhoaBoMon = new KhoaBoMon
                {
                    Id = mh.KhoaBoMonId.Value,
                    MaBoMon = DatabaseHelper.GetValue<string>(row, "MaBoMon") ?? string.Empty,
                    TenBoMon = DatabaseHelper.GetValue<string>(row, "TenBoMon") ?? string.Empty,
                    KhoaTrucThuoc = DatabaseHelper.GetValue<string>(row, "KhoaTrucThuoc") ?? string.Empty
                };
            }
            return mh;
        }

        public async Task<List<MonHoc>> LayDanhSachMonHocAsync()
        {
            string sql = @"
                SELECT m.*, k.MaBoMon, k.TenBoMon, k.KhoaTrucThuoc 
                FROM MonHoc m 
                LEFT JOIN KhoaBoMon k ON m.KhoaBoMonId = k.Id 
                ORDER BY m.TenMonHoc";

            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql);
            var list = new List<MonHoc>();
            foreach (DataRow r in dt.Rows)
            {
                list.Add(MapMonHoc(r));
            }
            return list;
        }

        public async Task<MonHoc?> LayMonHocTheoIdAsync(int id)
        {
            string sql = @"
                SELECT m.*, k.MaBoMon, k.TenBoMon, k.KhoaTrucThuoc 
                FROM MonHoc m 
                LEFT JOIN KhoaBoMon k ON m.KhoaBoMonId = k.Id 
                WHERE m.Id = @Id LIMIT 1";

            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql, new MySqlParameter("@Id", id));
            if (dt.Rows.Count == 0) return null;
            var mh = MapMonHoc(dt.Rows[0]);

            // Lấy danh sách chương
            mh.Chuongs = await LayDanhSachChuongTheoMonAsync(mh.Id);
            return mh;
        }

        public async Task<int> ThemMonHocAsync(MonHoc m)
        {
            string sql = @"
                INSERT INTO MonHoc (MaMonHoc, TenMonHoc, SoTinChi, BoMonQuanLy, KhoaBoMonId)
                VALUES (@MaMonHoc, @TenMonHoc, @SoTinChi, @BoMonQuanLy, @KhoaBoMonId);
                SELECT LAST_INSERT_ID();";

            var obj = await DatabaseHelper.ExecuteScalarAsync(sql,
                new MySqlParameter("@MaMonHoc", m.MaMonHoc),
                new MySqlParameter("@TenMonHoc", m.TenMonHoc),
                new MySqlParameter("@SoTinChi", m.SoTinChi),
                new MySqlParameter("@BoMonQuanLy", DatabaseHelper.ToDbVal(m.BoMonQuanLy)),
                new MySqlParameter("@KhoaBoMonId", DatabaseHelper.ToDbVal(m.KhoaBoMonId)));

            return Convert.ToInt32(obj);
        }

        public async Task<List<Chuong>> LayDanhSachChuongTheoMonAsync(int monHocId)
        {
            string sql = @"SELECT * FROM Chuong WHERE MonHocId = @MonHocId ORDER BY ThuTuChuong, Id";
            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql, new MySqlParameter("@MonHocId", monHocId));
            var list = new List<Chuong>();
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new Chuong
                {
                    Id = DatabaseHelper.GetValue<int>(r, "Id"),
                    TenChuong = DatabaseHelper.GetValue<string>(r, "TenChuong") ?? string.Empty,
                    ThuTuChuong = DatabaseHelper.GetValue<int>(r, "ThuTuChuong"),
                    MonHocId = DatabaseHelper.GetValue<int>(r, "MonHocId")
                });
            }
            return list;
        }

        public async Task<Chuong?> LayChuongTheoIdAsync(int id)
        {
            string sql = @"SELECT c.*, m.TenMonHoc, m.MaMonHoc 
                           FROM Chuong c 
                           JOIN MonHoc m ON c.MonHocId = m.Id 
                           WHERE c.Id = @Id LIMIT 1";
            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql, new MySqlParameter("@Id", id));
            if (dt.Rows.Count == 0) return null;
            var r = dt.Rows[0];
            return new Chuong
            {
                Id = DatabaseHelper.GetValue<int>(r, "Id"),
                TenChuong = DatabaseHelper.GetValue<string>(r, "TenChuong") ?? string.Empty,
                ThuTuChuong = DatabaseHelper.GetValue<int>(r, "ThuTuChuong"),
                MonHocId = DatabaseHelper.GetValue<int>(r, "MonHocId"),
                MonHoc = new MonHoc
                {
                    Id = DatabaseHelper.GetValue<int>(r, "MonHocId"),
                    TenMonHoc = DatabaseHelper.GetValue<string>(r, "TenMonHoc") ?? string.Empty,
                    MaMonHoc = DatabaseHelper.GetValue<string>(r, "MaMonHoc") ?? string.Empty
                }
            };
        }

        public async Task<int> ThemChuongAsync(Chuong c)
        {
            string sql = @"
                INSERT INTO Chuong (TenChuong, ThuTuChuong, MonHocId)
                VALUES (@TenChuong, @ThuTuChuong, @MonHocId);
                SELECT LAST_INSERT_ID();";

            var obj = await DatabaseHelper.ExecuteScalarAsync(sql,
                new MySqlParameter("@TenChuong", c.TenChuong),
                new MySqlParameter("@ThuTuChuong", c.ThuTuChuong),
                new MySqlParameter("@MonHocId", c.MonHocId));

            return Convert.ToInt32(obj);
        }

        public async Task<List<int>> LayMonHocIdsDuocPhanCongAsync(int userId)
        {
            string sql = "SELECT MonHocId FROM PhanCongMonHoc WHERE NguoiDungId = @UserId";
            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql, new MySqlParameter("@UserId", userId));
            var list = new List<int>();
            foreach (DataRow r in dt.Rows)
            {
                list.Add(DatabaseHelper.GetValue<int>(r, "MonHocId"));
            }
            return list;
        }

        public async Task<List<PhanCongMonHoc>> LayDanhSachPhanCongAsync()
        {
            string sql = @"
                SELECT p.*, u.HoTen, u.TenDangNhap, m.TenMonHoc, m.MaMonHoc 
                FROM PhanCongMonHoc p
                JOIN NguoiDung u ON p.NguoiDungId = u.Id
                JOIN MonHoc m ON p.MonHocId = m.Id
                ORDER BY m.TenMonHoc, u.HoTen";

            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql);
            var list = new List<PhanCongMonHoc>();
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new PhanCongMonHoc
                {
                    Id = DatabaseHelper.GetValue<int>(r, "Id"),
                    NguoiDungId = DatabaseHelper.GetValue<int>(r, "NguoiDungId"),
                    MonHocId = DatabaseHelper.GetValue<int>(r, "MonHocId"),
                    VaiTroMonHoc = DatabaseHelper.GetValue<string>(r, "VaiTroMonHoc") ?? "GiangVien",
                    NguoiDung = new NguoiDung
                    {
                        Id = DatabaseHelper.GetValue<int>(r, "NguoiDungId"),
                        HoTen = DatabaseHelper.GetValue<string>(r, "HoTen") ?? string.Empty,
                        TenDangNhap = DatabaseHelper.GetValue<string>(r, "TenDangNhap") ?? string.Empty
                    },
                    MonHoc = new MonHoc
                    {
                        Id = DatabaseHelper.GetValue<int>(r, "MonHocId"),
                        TenMonHoc = DatabaseHelper.GetValue<string>(r, "TenMonHoc") ?? string.Empty,
                        MaMonHoc = DatabaseHelper.GetValue<string>(r, "MaMonHoc") ?? string.Empty
                    }
                });
            }
            return list;
        }

        public async Task<bool> PhanCongGiangDayAsync(int nguoiDungId, int monHocId, string vaiTroMonHoc)
        {
            string checkSql = "SELECT COUNT(*) FROM PhanCongMonHoc WHERE NguoiDungId = @NguoiDungId AND MonHocId = @MonHocId";
            var count = Convert.ToInt64(await DatabaseHelper.ExecuteScalarAsync(checkSql,
                new MySqlParameter("@NguoiDungId", nguoiDungId),
                new MySqlParameter("@MonHocId", monHocId)) ?? 0);

            if (count > 0)
            {
                string updateSql = "UPDATE PhanCongMonHoc SET VaiTroMonHoc = @VaiTro WHERE NguoiDungId = @NguoiDungId AND MonHocId = @MonHocId";
                int rows = await DatabaseHelper.ExecuteNonQueryAsync(updateSql,
                    new MySqlParameter("@VaiTro", vaiTroMonHoc),
                    new MySqlParameter("@NguoiDungId", nguoiDungId),
                    new MySqlParameter("@MonHocId", monHocId));
                return rows > 0;
            }
            else
            {
                string insertSql = @"INSERT INTO PhanCongMonHoc (NguoiDungId, MonHocId, VaiTroMonHoc) 
                                     VALUES (@NguoiDungId, @MonHocId, @VaiTro)";
                int rows = await DatabaseHelper.ExecuteNonQueryAsync(insertSql,
                    new MySqlParameter("@NguoiDungId", nguoiDungId),
                    new MySqlParameter("@MonHocId", monHocId),
                    new MySqlParameter("@VaiTro", vaiTroMonHoc));
                return rows > 0;
            }
        }

        public async Task<List<CauHinhHeThong>> LayDanhSachCauHinhAsync()
        {
            string sql = "SELECT * FROM CauHinhHeThong ORDER BY MaThamSo";
            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql);
            var list = new List<CauHinhHeThong>();
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new CauHinhHeThong
                {
                    MaThamSo = DatabaseHelper.GetValue<string>(r, "MaThamSo") ?? string.Empty,
                    GiaTri = DatabaseHelper.GetValue<string>(r, "GiaTri") ?? string.Empty,
                    MoTa = DatabaseHelper.GetValue<string>(r, "MoTa")
                });
            }
            return list;
        }

        public async Task<CauHinhHeThong?> LayCauHinhTheoMaAsync(string maThamSo)
        {
            string sql = "SELECT * FROM CauHinhHeThong WHERE MaThamSo = @MaThamSo LIMIT 1";
            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql, new MySqlParameter("@MaThamSo", maThamSo));
            if (dt.Rows.Count == 0) return null;
            var r = dt.Rows[0];
            return new CauHinhHeThong
            {
                MaThamSo = DatabaseHelper.GetValue<string>(r, "MaThamSo") ?? string.Empty,
                GiaTri = DatabaseHelper.GetValue<string>(r, "GiaTri") ?? string.Empty,
                MoTa = DatabaseHelper.GetValue<string>(r, "MoTa")
            };
        }

        public async Task<bool> CapNhatCauHinhAsync(string maThamSo, string giaTri)
        {
            string sql = @"INSERT INTO CauHinhHeThong (MaThamSo, GiaTri) 
                           VALUES (@MaThamSo, @GiaTri) 
                           ON DUPLICATE KEY UPDATE GiaTri = @GiaTri";
            int rows = await DatabaseHelper.ExecuteNonQueryAsync(sql,
                new MySqlParameter("@MaThamSo", maThamSo),
                new MySqlParameter("@GiaTri", giaTri));
            return rows > 0;
        }

        public async Task GhiNhatKyAsync(int nguoiDungId, string hanhDong, string? chiTiet = null)
        {
            string sql = @"INSERT INTO NhatKyHeThong (HanhDong, ChiTiet, ThoiGian, NguoiDungId)
                           VALUES (@HanhDong, @ChiTiet, @ThoiGian, @NguoiDungId)";
            await DatabaseHelper.ExecuteNonQueryAsync(sql,
                new MySqlParameter("@HanhDong", hanhDong),
                new MySqlParameter("@ChiTiet", DatabaseHelper.ToDbVal(chiTiet)),
                new MySqlParameter("@ThoiGian", DateTime.Now),
                new MySqlParameter("@NguoiDungId", nguoiDungId));
        }

        public async Task<List<NhatKyHeThong>> LayDanhSachNhatKyAsync(int top = 100)
        {
            string sql = $@"
                SELECT n.*, u.HoTen, u.TenDangNhap 
                FROM NhatKyHeThong n 
                LEFT JOIN NguoiDung u ON n.NguoiDungId = u.Id 
                ORDER BY n.Id DESC 
                LIMIT {top}";

            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql);
            var list = new List<NhatKyHeThong>();
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new NhatKyHeThong
                {
                    Id = DatabaseHelper.GetValue<int>(r, "Id"),
                    HanhDong = DatabaseHelper.GetValue<string>(r, "HanhDong") ?? string.Empty,
                    ChiTiet = DatabaseHelper.GetValue<string>(r, "ChiTiet"),
                    ThoiGian = DatabaseHelper.GetValue<DateTime>(r, "ThoiGian"),
                    NguoiDungId = DatabaseHelper.GetValue<int>(r, "NguoiDungId"),
                    NguoiDung = new NguoiDung
                    {
                        Id = DatabaseHelper.GetValue<int>(r, "NguoiDungId"),
                        HoTen = DatabaseHelper.GetValue<string>(r, "HoTen") ?? string.Empty,
                        TenDangNhap = DatabaseHelper.GetValue<string>(r, "TenDangNhap") ?? string.Empty
                    }
                });
            }
            return list;
        }

        public async Task<int> DonPhanCongKhacBoMonAsync(int nguoiDungId, int? khoaBoMonIdMoi, string? tenBoMonMoi)
        {
            if (!khoaBoMonIdMoi.HasValue)
            {
                string sqlClearAll = "DELETE FROM PhanCongMonHoc WHERE NguoiDungId = @NguoiDungId";
                return await DatabaseHelper.ExecuteNonQueryAsync(sqlClearAll, new MySqlParameter("@NguoiDungId", nguoiDungId));
            }

            string sql = @"
                DELETE p FROM PhanCongMonHoc p
                JOIN MonHoc m ON p.MonHocId = m.Id
                WHERE p.NguoiDungId = @NguoiDungId
                  AND (
                      (m.KhoaBoMonId IS NOT NULL AND m.KhoaBoMonId <> @KhoaBoMonIdMoi)
                      OR (m.KhoaBoMonId IS NULL AND (@TenBoMonMoi IS NULL OR m.BoMonQuanLy <> @TenBoMonMoi))
                  )";

            return await DatabaseHelper.ExecuteNonQueryAsync(sql,
                new MySqlParameter("@NguoiDungId", nguoiDungId),
                new MySqlParameter("@KhoaBoMonIdMoi", khoaBoMonIdMoi.Value),
                new MySqlParameter("@TenBoMonMoi", DatabaseHelper.ToDbVal(tenBoMonMoi)));
        }
    }
}
