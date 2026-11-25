using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using DTO;
using MySqlConnector;

namespace DAL
{
    public class DeThiDAL
    {
        public static DotThi MapDotThi(DataRow row)
        {
            var dt = new DotThi
            {
                Id = DatabaseHelper.GetValue<int>(row, "Id"),
                MaDotThi = DatabaseHelper.GetValue<string>(row, "MaDotThi") ?? string.Empty,
                TenDotThi = DatabaseHelper.GetValue<string>(row, "TenDotThi") ?? string.Empty,
                NamHoc = DatabaseHelper.GetValue<string>(row, "NamHoc") ?? string.Empty,
                HocKy = DatabaseHelper.GetValue<string>(row, "HocKy") ?? string.Empty,
                NgayBatDau = DatabaseHelper.GetValue<DateTime>(row, "NgayBatDau"),
                NgayKetThuc = DatabaseHelper.GetValue<DateTime>(row, "NgayKetThuc"),
                TrangThai = DatabaseHelper.GetValue<string>(row, "TrangThai") ?? "DangMo",
                CanBoPhuTrachId = DatabaseHelper.GetValue<int>(row, "CanBoPhuTrachId")
            };

            if (row.Table.Columns.Contains("HoTenCanBo") && !row.IsNull("HoTenCanBo"))
            {
                dt.CanBoPhuTrach = new NguoiDung
                {
                    Id = dt.CanBoPhuTrachId,
                    HoTen = DatabaseHelper.GetValue<string>(row, "HoTenCanBo") ?? string.Empty,
                    TenDangNhap = DatabaseHelper.GetValue<string>(row, "TenDangNhapCanBo") ?? string.Empty
                };
            }

            return dt;
        }

        public async Task<List<DotThi>> LayDanhSachDotThiAsync()
        {
            string sql = @"
                SELECT d.*, u.HoTen AS HoTenCanBo, u.TenDangNhap AS TenDangNhapCanBo 
                FROM DotThi d
                JOIN NguoiDung u ON d.CanBoPhuTrachId = u.Id
                ORDER BY d.NgayBatDau DESC";

            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql);
            var list = new List<DotThi>();
            foreach (DataRow r in dt.Rows)
            {
                list.Add(MapDotThi(r));
            }
            return list;
        }

        public async Task<DotThi?> LayDotThiTheoIdAsync(int id)
        {
            string sql = @"
                SELECT d.*, u.HoTen AS HoTenCanBo, u.TenDangNhap AS TenDangNhapCanBo 
                FROM DotThi d
                JOIN NguoiDung u ON d.CanBoPhuTrachId = u.Id
                WHERE d.Id = @Id LIMIT 1";

            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql, new MySqlParameter("@Id", id));
            if (dt.Rows.Count == 0) return null;
            return MapDotThi(dt.Rows[0]);
        }

        public async Task<bool> KiemTraTonTaiMaDotThiAsync(string maDotThi)
        {
            string sql = "SELECT COUNT(*) FROM DotThi WHERE MaDotThi = @MaDotThi";
            var obj = await DatabaseHelper.ExecuteScalarAsync(sql, new MySqlParameter("@MaDotThi", maDotThi));
            return Convert.ToInt64(obj ?? 0) > 0;
        }

        public async Task<int> ThemDotThiAsync(DotThi dt)
        {
            string sql = @"
                INSERT INTO DotThi (MaDotThi, TenDotThi, NamHoc, HocKy, NgayBatDau, NgayKetThuc, TrangThai, CanBoPhuTrachId)
                VALUES (@MaDotThi, @TenDotThi, @NamHoc, @HocKy, @NgayBatDau, @NgayKetThuc, @TrangThai, @CanBoPhuTrachId);
                SELECT LAST_INSERT_ID();";

            var obj = await DatabaseHelper.ExecuteScalarAsync(sql,
                new MySqlParameter("@MaDotThi", dt.MaDotThi),
                new MySqlParameter("@TenDotThi", dt.TenDotThi),
                new MySqlParameter("@NamHoc", dt.NamHoc),
                new MySqlParameter("@HocKy", dt.HocKy),
                new MySqlParameter("@NgayBatDau", dt.NgayBatDau),
                new MySqlParameter("@NgayKetThuc", dt.NgayKetThuc),
                new MySqlParameter("@TrangThai", dt.TrangThai),
                new MySqlParameter("@CanBoPhuTrachId", dt.CanBoPhuTrachId));

            return Convert.ToInt32(obj);
        }

        public async Task CapNhatTrangThaiDotThiAsync(int dotThiId, string trangThaiMoi)
        {
            string sql = "UPDATE DotThi SET TrangThai = @TrangThai WHERE Id = @Id";
            await DatabaseHelper.ExecuteNonQueryAsync(sql,
                new MySqlParameter("@TrangThai", trangThaiMoi),
                new MySqlParameter("@Id", dotThiId));
        }

        public static DeThiGoc MapDeThiGoc(DataRow row)
        {
            var de = new DeThiGoc
            {
                Id = DatabaseHelper.GetValue<int>(row, "Id"),
                MaDeGoc = DatabaseHelper.GetValue<string>(row, "MaDeGoc") ?? string.Empty,
                TenDeThi = DatabaseHelper.GetValue<string>(row, "TenDeThi") ?? string.Empty,
                HocKy = DatabaseHelper.GetValue<string>(row, "HocKy"),
                HinhThucThi = DatabaseHelper.GetValue<string>(row, "HinhThucThi") ?? "HonHop",
                ThoiGianLamBai = DatabaseHelper.GetValue<int>(row, "ThoiGianLamBai"),
                TongDiem = DatabaseHelper.GetValue<decimal>(row, "TongDiem"),
                TrangThai = DatabaseHelper.GetValue<string>(row, "TrangThai") ?? "BanThao",
                MatKhauFile = DatabaseHelper.GetValue<string>(row, "MatKhauFile"),
                NgayXuatBan = DatabaseHelper.GetValue<DateTime?>(row, "NgayXuatBan"),
                NgayTao = DatabaseHelper.GetValue<DateTime>(row, "NgayTao"),
                MaTranId = DatabaseHelper.GetValue<int?>(row, "MaTranId"),
                MonHocId = DatabaseHelper.GetValue<int>(row, "MonHocId"),
                DotThiId = DatabaseHelper.GetValue<int?>(row, "DotThiId"),
                NguoiTaoId = DatabaseHelper.GetValue<int>(row, "NguoiTaoId")
            };

            if (row.Table.Columns.Contains("TenMonHoc") && !row.IsNull("TenMonHoc"))
            {
                de.MonHoc = new MonHoc
                {
                    Id = de.MonHocId,
                    TenMonHoc = DatabaseHelper.GetValue<string>(row, "TenMonHoc") ?? string.Empty,
                    MaMonHoc = DatabaseHelper.GetValue<string>(row, "MaMonHoc") ?? string.Empty
                };
            }

            if (de.DotThiId.HasValue && row.Table.Columns.Contains("TenDotThi") && !row.IsNull("TenDotThi"))
            {
                de.DotThi = new DotThi
                {
                    Id = de.DotThiId.Value,
                    MaDotThi = DatabaseHelper.GetValue<string>(row, "MaDotThi") ?? string.Empty,
                    TenDotThi = DatabaseHelper.GetValue<string>(row, "TenDotThi") ?? string.Empty
                };
            }

            if (de.MaTranId.HasValue && row.Table.Columns.Contains("TenMaTran") && !row.IsNull("TenMaTran"))
            {
                de.MaTranDe = new MaTranDe
                {
                    Id = de.MaTranId.Value,
                    TenMaTran = DatabaseHelper.GetValue<string>(row, "TenMaTran") ?? string.Empty
                };
            }

            return de;
        }

        public async Task<List<DeThiGoc>> LayDanhSachDeThiGocAsync()
        {
            string sql = @"
                SELECT d.*, m.TenMonHoc, m.MaMonHoc, dt.MaDotThi, dt.TenDotThi, mt.TenMaTran 
                FROM DeThiGoc d
                JOIN MonHoc m ON d.MonHocId = m.Id
                LEFT JOIN DotThi dt ON d.DotThiId = dt.Id
                LEFT JOIN MaTranDe mt ON d.MaTranId = mt.Id
                ORDER BY d.NgayTao DESC";

            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql);
            var list = new List<DeThiGoc>();
            var ids = new List<int>();

            foreach (DataRow r in dt.Rows)
            {
                var de = MapDeThiGoc(r);
                list.Add(de);
                ids.Add(de.Id);
            }

            if (ids.Count > 0)
            {
                string idsStr = string.Join(",", ids);
                string sqlPhu = $"SELECT * FROM MaDePhu WHERE DeThiGocId IN ({idsStr})";
                var dtPhu = await DatabaseHelper.ExecuteDataTableAsync(sqlPhu);
                var dictPhu = new Dictionary<int, List<MaDePhu>>();
                foreach (DataRow r in dtPhu.Rows)
                {
                    int deGocId = DatabaseHelper.GetValue<int>(r, "DeThiGocId");
                    if (!dictPhu.ContainsKey(deGocId)) dictPhu[deGocId] = new List<MaDePhu>();
                    dictPhu[deGocId].Add(new MaDePhu
                    {
                        Id = DatabaseHelper.GetValue<int>(r, "Id"),
                        MaDe = DatabaseHelper.GetValue<string>(r, "MaDe") ?? string.Empty,
                        NgayTao = DatabaseHelper.GetValue<DateTime>(r, "NgayTao"),
                        DeThiGocId = deGocId
                    });
                }

                foreach (var de in list)
                {
                    if (dictPhu.TryGetValue(de.Id, out var phus))
                    {
                        de.MaDePhus = phus;
                    }
                }
            }

            return list;
        }

        public async Task<DeThiGoc?> LayChiTietDeThiGocAsync(int id)
        {
            string sql = @"
                SELECT d.*, m.TenMonHoc, m.MaMonHoc, dt.MaDotThi, dt.TenDotThi, mt.TenMaTran 
                FROM DeThiGoc d
                JOIN MonHoc m ON d.MonHocId = m.Id
                LEFT JOIN DotThi dt ON d.DotThiId = dt.Id
                LEFT JOIN MaTranDe mt ON d.MaTranId = mt.Id
                WHERE d.Id = @Id LIMIT 1";

            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql, new MySqlParameter("@Id", id));
            if (dt.Rows.Count == 0) return null;

            var de = MapDeThiGoc(dt.Rows[0]);

            // Lấy ChiTietDeThiGocs
            string sqlCt = @"
                SELECT ct.*, c.NoiDung, c.LoaiCauHoi, c.MucDo, c.TrangThai 
                FROM ChiTietDeThiGoc ct
                JOIN CauHoi c ON ct.CauHoiId = c.Id
                WHERE ct.DeThiGocId = @DeThiGocId
                ORDER BY ct.ThuTuCauHoi";

            var dtCt = await DatabaseHelper.ExecuteDataTableAsync(sqlCt, new MySqlParameter("@DeThiGocId", id));
            foreach (DataRow r in dtCt.Rows)
            {
                string loai = DatabaseHelper.GetValue<string>(r, "LoaiCauHoi") ?? "TracNghiem";
                CauHoi ch = loai == "TracNghiem" ? new CauHoiTracNghiem() : new CauHoiTuLuan();
                ch.Id = DatabaseHelper.GetValue<int>(r, "CauHoiId");
                ch.NoiDung = DatabaseHelper.GetValue<string>(r, "NoiDung") ?? string.Empty;
                ch.LoaiCauHoi = loai;
                ch.MucDo = DatabaseHelper.GetValue<string>(r, "MucDo") ?? "De";
                ch.TrangThai = DatabaseHelper.GetValue<string>(r, "TrangThai") ?? "DaDuyet";

                de.ChiTietDeThiGocs.Add(new ChiTietDeThiGoc
                {
                    Id = DatabaseHelper.GetValue<int>(r, "Id"),
                    DeThiGocId = id,
                    CauHoiId = ch.Id,
                    PhanThi = DatabaseHelper.GetValue<string>(r, "PhanThi") ?? "TracNghiem",
                    ThuTuCauHoi = DatabaseHelper.GetValue<int>(r, "ThuTuCauHoi"),
                    DiemCauHoi = DatabaseHelper.GetValue<decimal>(r, "DiemCauHoi"),
                    CauHoi = ch
                });
            }

            // Lấy MaDePhus
            string sqlPhu = "SELECT * FROM MaDePhu WHERE DeThiGocId = @DeThiGocId ORDER BY MaDe";
            var dtPhu = await DatabaseHelper.ExecuteDataTableAsync(sqlPhu, new MySqlParameter("@DeThiGocId", id));
            foreach (DataRow r in dtPhu.Rows)
            {
                var phu = new MaDePhu
                {
                    Id = DatabaseHelper.GetValue<int>(r, "Id"),
                    MaDe = DatabaseHelper.GetValue<string>(r, "MaDe") ?? string.Empty,
                    NgayTao = DatabaseHelper.GetValue<DateTime>(r, "NgayTao"),
                    DeThiGocId = id
                };

                // Lấy ChiTietDeThis của mã đề phụ
                string sqlCtPhu = @"
                    SELECT ctp.*, c.NoiDung, c.LoaiCauHoi 
                    FROM ChiTietDeThi ctp
                    JOIN CauHoi c ON ctp.CauHoiId = c.Id
                    WHERE ctp.MaDePhuId = @MaDePhuId
                    ORDER BY ctp.ThuTuCauHoi";

                var dtCtPhu = await DatabaseHelper.ExecuteDataTableAsync(sqlCtPhu, new MySqlParameter("@MaDePhuId", phu.Id));
                foreach (DataRow rc in dtCtPhu.Rows)
                {
                    string loai = DatabaseHelper.GetValue<string>(rc, "LoaiCauHoi") ?? "TracNghiem";
                    CauHoi ch = loai == "TracNghiem" ? new CauHoiTracNghiem() : new CauHoiTuLuan();
                    ch.Id = DatabaseHelper.GetValue<int>(rc, "CauHoiId");
                    ch.NoiDung = DatabaseHelper.GetValue<string>(rc, "NoiDung") ?? string.Empty;

                    phu.ChiTietDeThis.Add(new ChiTietDeThi
                    {
                        Id = DatabaseHelper.GetValue<int>(rc, "Id"),
                        MaDePhuId = phu.Id,
                        CauHoiId = ch.Id,
                        PhanThi = DatabaseHelper.GetValue<string>(rc, "PhanThi") ?? "TracNghiem",
                        ThuTuCauHoi = DatabaseHelper.GetValue<int>(rc, "ThuTuCauHoi"),
                        ThuTuDapAn = DatabaseHelper.GetValue<string>(rc, "ThuTuDapAn"),
                        DapAnDungSauTron = DatabaseHelper.GetValue<string>(rc, "DapAnDungSauTron"),
                        DiemCauHoi = DatabaseHelper.GetValue<decimal>(rc, "DiemCauHoi"),
                        CauHoi = ch
                    });
                }

                de.MaDePhus.Add(phu);
            }

            return de;
        }

        public async Task<int> TaoDeThiGocAsync(DeThiGoc deGoc, List<ChiTietDeThiGoc> chiTiets)
        {
            await using var conn = DatabaseHelper.GetConnection();
            await conn.OpenAsync();
            await using var trans = await conn.BeginTransactionAsync();
            try
            {
                string sql = @"
                    INSERT INTO DeThiGoc (MaDeGoc, TenDeThi, HocKy, HinhThucThi, ThoiGianLamBai, TongDiem, TrangThai, MatKhauFile, NgayXuatBan, NgayTao, MaTranId, MonHocId, DotThiId, NguoiTaoId)
                    VALUES (@MaDeGoc, @TenDeThi, @HocKy, @HinhThucThi, @ThoiGianLamBai, @TongDiem, @TrangThai, @MatKhauFile, @NgayXuatBan, @NgayTao, @MaTranId, @MonHocId, @DotThiId, @NguoiTaoId);
                    SELECT LAST_INSERT_ID();";

                var obj = await DatabaseHelper.ExecuteScalarAsync(sql, conn, trans,
                    new MySqlParameter("@MaDeGoc", deGoc.MaDeGoc),
                    new MySqlParameter("@TenDeThi", deGoc.TenDeThi),
                    new MySqlParameter("@HocKy", DatabaseHelper.ToDbVal(deGoc.HocKy)),
                    new MySqlParameter("@HinhThucThi", deGoc.HinhThucThi),
                    new MySqlParameter("@ThoiGianLamBai", deGoc.ThoiGianLamBai),
                    new MySqlParameter("@TongDiem", deGoc.TongDiem),
                    new MySqlParameter("@TrangThai", deGoc.TrangThai),
                    new MySqlParameter("@MatKhauFile", DatabaseHelper.ToDbVal(deGoc.MatKhauFile)),
                    new MySqlParameter("@NgayXuatBan", DatabaseHelper.ToDbVal(deGoc.NgayXuatBan)),
                    new MySqlParameter("@NgayTao", deGoc.NgayTao),
                    new MySqlParameter("@MaTranId", DatabaseHelper.ToDbVal(deGoc.MaTranId)),
                    new MySqlParameter("@MonHocId", deGoc.MonHocId),
                    new MySqlParameter("@DotThiId", DatabaseHelper.ToDbVal(deGoc.DotThiId)),
                    new MySqlParameter("@NguoiTaoId", deGoc.NguoiTaoId));

                int newId = Convert.ToInt32(obj);

                foreach (var ct in chiTiets)
                {
                    string sqlCt = @"
                        INSERT INTO ChiTietDeThiGoc (DeThiGocId, CauHoiId, PhanThi, ThuTuCauHoi, DiemCauHoi)
                        VALUES (@DeThiGocId, @CauHoiId, @PhanThi, @ThuTuCauHoi, @DiemCauHoi);";
                    await DatabaseHelper.ExecuteNonQueryAsync(sqlCt, conn, trans,
                        new MySqlParameter("@DeThiGocId", newId),
                        new MySqlParameter("@CauHoiId", ct.CauHoiId),
                        new MySqlParameter("@PhanThi", ct.PhanThi),
                        new MySqlParameter("@ThuTuCauHoi", ct.ThuTuCauHoi),
                        new MySqlParameter("@DiemCauHoi", ct.DiemCauHoi));
                }

                await trans.CommitAsync();
                return newId;
            }
            catch
            {
                await trans.RollbackAsync();
                throw;
            }
        }

        public async Task CapNhatTrangThaiDeGocAsync(int id, string trangThai)
        {
            string sql = "UPDATE DeThiGoc SET TrangThai = @TrangThai WHERE Id = @Id";
            await DatabaseHelper.ExecuteNonQueryAsync(sql,
                new MySqlParameter("@TrangThai", trangThai),
                new MySqlParameter("@Id", id));
        }

        public async Task CapNhatXuatBanDeGocAsync(int id, string? matKhau)
        {
            string sql = @"UPDATE DeThiGoc 
                           SET TrangThai = 'DaXuatBan', MatKhauFile = @MatKhau, NgayXuatBan = @NgayXuatBan 
                           WHERE Id = @Id";
            await DatabaseHelper.ExecuteNonQueryAsync(sql,
                new MySqlParameter("@MatKhau", DatabaseHelper.ToDbVal(matKhau)),
                new MySqlParameter("@NgayXuatBan", DateTime.Now),
                new MySqlParameter("@Id", id));
        }

        public async Task LuuCacMaDePhuAsync(int deThiGocId, List<MaDePhu> dsMaDePhu)
        {
            await using var conn = DatabaseHelper.GetConnection();
            await conn.OpenAsync();
            await using var trans = await conn.BeginTransactionAsync();
            try
            {
                // Xóa chi tiết đề thi cũ và mã đề phụ cũ
                string sqlDelCt = @"DELETE FROM ChiTietDeThi WHERE MaDePhuId IN (SELECT Id FROM MaDePhu WHERE DeThiGocId = @DeGocId)";
                await DatabaseHelper.ExecuteNonQueryAsync(sqlDelCt, conn, trans, new MySqlParameter("@DeGocId", deThiGocId));

                string sqlDelPhu = "DELETE FROM MaDePhu WHERE DeThiGocId = @DeGocId";
                await DatabaseHelper.ExecuteNonQueryAsync(sqlDelPhu, conn, trans, new MySqlParameter("@DeGocId", deThiGocId));

                foreach (var phu in dsMaDePhu)
                {
                    string sqlPhu = @"INSERT INTO MaDePhu (MaDe, NgayTao, DeThiGocId) 
                                      VALUES (@MaDe, @NgayTao, @DeThiGocId); 
                                      SELECT LAST_INSERT_ID();";
                    var obj = await DatabaseHelper.ExecuteScalarAsync(sqlPhu, conn, trans,
                        new MySqlParameter("@MaDe", phu.MaDe),
                        new MySqlParameter("@NgayTao", phu.NgayTao),
                        new MySqlParameter("@DeThiGocId", deThiGocId));

                    int phuId = Convert.ToInt32(obj);

                    foreach (var ct in phu.ChiTietDeThis)
                    {
                        string sqlCt = @"
                            INSERT INTO ChiTietDeThi (MaDePhuId, CauHoiId, PhanThi, ThuTuCauHoi, ThuTuDapAn, DapAnDungSauTron, DiemCauHoi)
                            VALUES (@MaDePhuId, @CauHoiId, @PhanThi, @ThuTuCauHoi, @ThuTuDapAn, @DapAnDungSauTron, @DiemCauHoi)";
                        await DatabaseHelper.ExecuteNonQueryAsync(sqlCt, conn, trans,
                            new MySqlParameter("@MaDePhuId", phuId),
                            new MySqlParameter("@CauHoiId", ct.CauHoiId),
                            new MySqlParameter("@PhanThi", ct.PhanThi),
                            new MySqlParameter("@ThuTuCauHoi", ct.ThuTuCauHoi),
                            new MySqlParameter("@ThuTuDapAn", DatabaseHelper.ToDbVal(ct.ThuTuDapAn)),
                            new MySqlParameter("@DapAnDungSauTron", DatabaseHelper.ToDbVal(ct.DapAnDungSauTron)),
                            new MySqlParameter("@DiemCauHoi", ct.DiemCauHoi));
                    }
                }

                // Cập nhật trạng thái đề gốc thành DaTron
                await DatabaseHelper.ExecuteNonQueryAsync("UPDATE DeThiGoc SET TrangThai = 'DaTron' WHERE Id = @Id",
                    conn, trans, new MySqlParameter("@Id", deThiGocId));

                await trans.CommitAsync();
            }
            catch
            {
                await trans.RollbackAsync();
                throw;
            }
        }

        public async Task<Dictionary<int, List<DapAnTracNghiem>>> LayMapDapAnTracNghiemAsync(List<int> cauHoiIds)
        {
            var dict = new Dictionary<int, List<DapAnTracNghiem>>();
            if (cauHoiIds == null || cauHoiIds.Count == 0) return dict;

            string idsStr = string.Join(",", cauHoiIds);
            string sql = $"SELECT * FROM DapAnTracNghiem WHERE CauHoiId IN ({idsStr}) ORDER BY CauHoiId, ThuTuMacDinh";
            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql);

            foreach (DataRow r in dt.Rows)
            {
                int chId = DatabaseHelper.GetValue<int>(r, "CauHoiId");
                if (!dict.ContainsKey(chId)) dict[chId] = new List<DapAnTracNghiem>();
                dict[chId].Add(new DapAnTracNghiem
                {
                    Id = DatabaseHelper.GetValue<int>(r, "Id"),
                    CauHoiId = chId,
                    NoiDungDapAn = DatabaseHelper.GetValue<string>(r, "NoiDungDapAn") ?? string.Empty,
                    LaDapAnDung = DatabaseHelper.GetValue<bool>(r, "LaDapAnDung"),
                    ThuTuMacDinh = DatabaseHelper.GetValue<int>(r, "ThuTuMacDinh")
                });
            }

            return dict;
        }

        public async Task<Dictionary<int, DapAnTuLuan>> LayMapDapAnTuLuanAsync(List<int> cauHoiIds)
        {
            var dict = new Dictionary<int, DapAnTuLuan>();
            if (cauHoiIds == null || cauHoiIds.Count == 0) return dict;

            string idsStr = string.Join(",", cauHoiIds);
            string sql = $"SELECT * FROM DapAnTuLuan WHERE CauHoiId IN ({idsStr})";
            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql);

            foreach (DataRow r in dt.Rows)
            {
                int chId = DatabaseHelper.GetValue<int>(r, "CauHoiId");
                dict[chId] = new DapAnTuLuan
                {
                    CauHoiId = chId,
                    HuongDanCham = DatabaseHelper.GetValue<string>(r, "HuongDanCham") ?? string.Empty,
                    ThangDiemChiTiet = DatabaseHelper.GetValue<string>(r, "ThangDiemChiTiet"),
                    DiemMacDinh = DatabaseHelper.GetValue<decimal>(r, "DiemMacDinh"),
                    SoDongGoiY = DatabaseHelper.GetValue<int>(r, "SoDongGoiY")
                };
            }

            return dict;
        }

        public async Task<List<BaoCaoKhaoThiDto>> ThongKeKhaoThiAsync()
        {
            string sql = @"
                SELECT 
                    m.Id AS MonHocId,
                    m.TenMonHoc,
                    COUNT(DISTINCT CASE WHEN c.TrangThai = 'DaDuyet' THEN c.Id END) AS TongCauDaDuyet,
                    COUNT(DISTINCT CASE WHEN c.TrangThai = 'DaDuyet' AND c.LoaiCauHoi = 'TracNghiem' THEN c.Id END) AS SoCauTracNghiem,
                    COUNT(DISTINCT CASE WHEN c.TrangThai = 'DaDuyet' AND c.LoaiCauHoi = 'TuLuan' THEN c.Id END) AS SoCauTuLuan,
                    COUNT(DISTINCT CASE WHEN c.TrangThai = 'DaDuyet' AND ct.Id IS NOT NULL THEN c.Id END) AS SoCauDaSuDung,
                    COUNT(DISTINCT d.Id) AS SoDeThiDaTao
                FROM MonHoc m
                LEFT JOIN Chuong ch ON m.Id = ch.MonHocId
                LEFT JOIN CauHoi c ON ch.Id = c.ChuongId
                LEFT JOIN ChiTietDeThiGoc ct ON c.Id = ct.CauHoiId
                LEFT JOIN DeThiGoc d ON m.Id = d.MonHocId
                GROUP BY m.Id, m.TenMonHoc
                ORDER BY m.TenMonHoc";

            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql);
            var list = new List<BaoCaoKhaoThiDto>();
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new BaoCaoKhaoThiDto
                {
                    TenMonHoc = DatabaseHelper.GetValue<string>(r, "TenMonHoc") ?? string.Empty,
                    TongCauDaDuyet = Convert.ToInt32(r["TongCauDaDuyet"]),
                    SoCauTracNghiem = Convert.ToInt32(r["SoCauTracNghiem"]),
                    SoCauTuLuan = Convert.ToInt32(r["SoCauTuLuan"]),
                    SoCauDaSuDung = Convert.ToInt32(r["SoCauDaSuDung"]),
                    SoDeThiDaTao = Convert.ToInt32(r["SoDeThiDaTao"])
                });
            }
            return list;
        }

        public async Task<Dictionary<int, (int SoLanTrongDot, int TongSoLan)>> LaySoLanSuDungCauHoiTrongMonAsync(int monHocId, int? dotThiId = null)
        {
            var pList = new List<MySqlParameter> { new MySqlParameter("@MonHocId", monHocId) };
            string dotSelect = dotThiId.HasValue
                ? "SUM(CASE WHEN d.DotThiId = @DotThiId THEN 1 ELSE 0 END) AS SoLanTrongDot"
                : "0 AS SoLanTrongDot";

            if (dotThiId.HasValue)
            {
                pList.Add(new MySqlParameter("@DotThiId", dotThiId.Value));
            }

            string sql = $@"
                SELECT ct.CauHoiId,
                       COUNT(*) AS TongSoLan,
                       {dotSelect}
                FROM ChiTietDeThiGoc ct
                JOIN DeThiGoc d ON ct.DeThiGocId = d.Id
                WHERE d.MonHocId = @MonHocId
                GROUP BY ct.CauHoiId";

            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql, pList.ToArray());
            var map = new Dictionary<int, (int SoLanTrongDot, int TongSoLan)>();
            foreach (DataRow r in dt.Rows)
            {
                int chId = DatabaseHelper.GetValue<int>(r, "CauHoiId");
                int tong = Convert.ToInt32(r["TongSoLan"]);
                int trongDot = Convert.ToInt32(r["SoLanTrongDot"]);
                map[chId] = (trongDot, tong);
            }
            return map;
        }
    }
}
