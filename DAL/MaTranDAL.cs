using System.Linq;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using DTO;
using MySqlConnector;

namespace DAL
{
    public class MaTranDAL
    {
        public static MaTranDe MapMaTran(DataRow row)
        {
            var mt = new MaTranDe
            {
                Id = DatabaseHelper.GetValue<int>(row, "Id"),
                TenMaTran = DatabaseHelper.GetValue<string>(row, "TenMaTran") ?? string.Empty,
                HinhThucThi = DatabaseHelper.GetValue<string>(row, "HinhThucThi") ?? "HonHop",
                TongSoCau = DatabaseHelper.GetValue<int>(row, "TongSoCau"),
                ThoiGianLamBai = DatabaseHelper.GetValue<int>(row, "ThoiGianLamBai"),
                TongDiem = DatabaseHelper.GetValue<decimal>(row, "TongDiem"),
                TongDiemTracNghiem = DatabaseHelper.GetValue<decimal>(row, "TongDiemTracNghiem"),
                TongDiemTuLuan = DatabaseHelper.GetValue<decimal>(row, "TongDiemTuLuan"),
                TrangThai = DatabaseHelper.GetValue<string>(row, "TrangThai") ?? "Nhap",
                NgayTao = DatabaseHelper.GetValue<DateTime>(row, "NgayTao"),
                MonHocId = DatabaseHelper.GetValue<int>(row, "MonHocId"),
                NguoiTaoId = DatabaseHelper.GetValue<int>(row, "NguoiTaoId")
            };

            if (row.Table.Columns.Contains("TenMonHoc") && !row.IsNull("TenMonHoc"))
            {
                mt.MonHoc = new MonHoc
                {
                    Id = mt.MonHocId,
                    TenMonHoc = DatabaseHelper.GetValue<string>(row, "TenMonHoc") ?? string.Empty,
                    MaMonHoc = DatabaseHelper.GetValue<string>(row, "MaMonHoc") ?? string.Empty
                };
            }

            if (row.Table.Columns.Contains("HoTenNguoiTao") && !row.IsNull("HoTenNguoiTao"))
            {
                mt.NguoiTao = new NguoiDung
                {
                    Id = mt.NguoiTaoId,
                    HoTen = DatabaseHelper.GetValue<string>(row, "HoTenNguoiTao") ?? string.Empty,
                    TenDangNhap = DatabaseHelper.GetValue<string>(row, "TenDangNhapNguoiTao") ?? string.Empty
                };
            }

            return mt;
        }

        public async Task<List<MaTranDe>> LayDanhSachMaTranAsync(int? monHocId = null, string? trangThai = null)
        {
            var pList = new List<MySqlParameter>();
            string sql = @"
                SELECT mt.*, m.TenMonHoc, m.MaMonHoc, u.HoTen AS HoTenNguoiTao, u.TenDangNhap AS TenDangNhapNguoiTao 
                FROM MaTranDe mt
                JOIN MonHoc m ON mt.MonHocId = m.Id
                JOIN NguoiDung u ON mt.NguoiTaoId = u.Id
                WHERE 1=1 ";

            if (monHocId.HasValue && monHocId.Value > 0)
            {
                sql += " AND mt.MonHocId = @MonHocId ";
                pList.Add(new MySqlParameter("@MonHocId", monHocId.Value));
            }
            if (!string.IsNullOrEmpty(trangThai))
            {
                sql += " AND mt.TrangThai = @TrangThai ";
                pList.Add(new MySqlParameter("@TrangThai", trangThai));
            }
            sql += " ORDER BY mt.Id DESC";

            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql, pList.ToArray());
            var list = new List<MaTranDe>();
            foreach (DataRow r in dt.Rows)
            {
                list.Add(MapMaTran(r));
            }

            if (list.Count > 0)
            {
                var mtIds = string.Join(",", list.Select(x => x.Id));
                string sqlCt = $@"
                    SELECT ct.*, c.TenChuong 
                    FROM ChiTietMaTran ct
                    JOIN Chuong c ON ct.ChuongId = c.Id
                    WHERE ct.MaTranId IN ({mtIds})
                    ORDER BY ct.Id";

                var dtCt = await DatabaseHelper.ExecuteDataTableAsync(sqlCt);
                var dictCt = new Dictionary<int, List<ChiTietMaTran>>();
                foreach (DataRow r in dtCt.Rows)
                {
                    int mtId = DatabaseHelper.GetValue<int>(r, "MaTranId");
                    if (!dictCt.ContainsKey(mtId)) dictCt[mtId] = new List<ChiTietMaTran>();
                    dictCt[mtId].Add(new ChiTietMaTran
                    {
                        Id = DatabaseHelper.GetValue<int>(r, "Id"),
                        MaTranId = mtId,
                        ChuongId = DatabaseHelper.GetValue<int>(r, "ChuongId"),
                        LoaiCauHoi = DatabaseHelper.GetValue<string>(r, "LoaiCauHoi") ?? "TracNghiem",
                        MucDo = DatabaseHelper.GetValue<string>(r, "MucDo") ?? "De",
                        SoLuongCau = DatabaseHelper.GetValue<int>(r, "SoLuongCau"),
                        DiemMoiCau = DatabaseHelper.GetValue<decimal>(r, "DiemMoiCau"),
                        Chuong = new Chuong
                        {
                            Id = DatabaseHelper.GetValue<int>(r, "ChuongId"),
                            TenChuong = DatabaseHelper.GetValue<string>(r, "TenChuong") ?? string.Empty
                        }
                    });
                }

                foreach (var mt in list)
                {
                    if (dictCt.ContainsKey(mt.Id))
                    {
                        mt.ChiTietMaTrans = dictCt[mt.Id];
                    }
                }
            }

            return list;
        }

        public async Task<MaTranDe?> LayChiTietMaTranAsync(int id)
        {
            string sql = @"
                SELECT mt.*, m.TenMonHoc, m.MaMonHoc, u.HoTen AS HoTenNguoiTao, u.TenDangNhap AS TenDangNhapNguoiTao 
                FROM MaTranDe mt
                JOIN MonHoc m ON mt.MonHocId = m.Id
                JOIN NguoiDung u ON mt.NguoiTaoId = u.Id
                WHERE mt.Id = @Id LIMIT 1";

            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql, new MySqlParameter("@Id", id));
            if (dt.Rows.Count == 0) return null;
            var mt = MapMaTran(dt.Rows[0]);

            // Lấy chi tiết ma trận
            string sqlCt = @"
                SELECT ct.*, c.TenChuong 
                FROM ChiTietMaTran ct
                JOIN Chuong c ON ct.ChuongId = c.Id
                WHERE ct.MaTranId = @MaTranId
                ORDER BY ct.Id";

            var dtCt = await DatabaseHelper.ExecuteDataTableAsync(sqlCt, new MySqlParameter("@MaTranId", id));
            foreach (DataRow r in dtCt.Rows)
            {
                mt.ChiTietMaTrans.Add(new ChiTietMaTran
                {
                    Id = DatabaseHelper.GetValue<int>(r, "Id"),
                    MaTranId = id,
                    ChuongId = DatabaseHelper.GetValue<int>(r, "ChuongId"),
                    LoaiCauHoi = DatabaseHelper.GetValue<string>(r, "LoaiCauHoi") ?? "TracNghiem",
                    MucDo = DatabaseHelper.GetValue<string>(r, "MucDo") ?? "De",
                    SoLuongCau = DatabaseHelper.GetValue<int>(r, "SoLuongCau"),
                    DiemMoiCau = DatabaseHelper.GetValue<decimal>(r, "DiemMoiCau"),
                    Chuong = new Chuong
                    {
                        Id = DatabaseHelper.GetValue<int>(r, "ChuongId"),
                        TenChuong = DatabaseHelper.GetValue<string>(r, "TenChuong") ?? string.Empty
                    }
                });
            }

            return mt;
        }

        public async Task<int> TaoMaTranAsync(MaTranDe maTran, List<ChiTietMaTran> chiTiets)
        {
            await using var conn = DatabaseHelper.GetConnection();
            await conn.OpenAsync();
            await using var trans = await conn.BeginTransactionAsync();
            try
            {
                string sqlMt = @"
                    INSERT INTO MaTranDe (TenMaTran, HinhThucThi, TongSoCau, ThoiGianLamBai, TongDiem, TongDiemTracNghiem, TongDiemTuLuan, TrangThai, NgayTao, MonHocId, NguoiTaoId)
                    VALUES (@TenMaTran, @HinhThucThi, @TongSoCau, @ThoiGianLamBai, @TongDiem, @TongDiemTracNghiem, @TongDiemTuLuan, @TrangThai, @NgayTao, @MonHocId, @NguoiTaoId);
                    SELECT LAST_INSERT_ID();";

                var obj = await DatabaseHelper.ExecuteScalarAsync(sqlMt, conn, trans,
                    new MySqlParameter("@TenMaTran", maTran.TenMaTran),
                    new MySqlParameter("@HinhThucThi", maTran.HinhThucThi),
                    new MySqlParameter("@TongSoCau", maTran.TongSoCau),
                    new MySqlParameter("@ThoiGianLamBai", maTran.ThoiGianLamBai),
                    new MySqlParameter("@TongDiem", maTran.TongDiem),
                    new MySqlParameter("@TongDiemTracNghiem", maTran.TongDiemTracNghiem),
                    new MySqlParameter("@TongDiemTuLuan", maTran.TongDiemTuLuan),
                    new MySqlParameter("@TrangThai", maTran.TrangThai),
                    new MySqlParameter("@NgayTao", maTran.NgayTao),
                    new MySqlParameter("@MonHocId", maTran.MonHocId),
                    new MySqlParameter("@NguoiTaoId", maTran.NguoiTaoId));

                int newId = Convert.ToInt32(obj);

                foreach (var ct in chiTiets)
                {
                    string sqlCt = @"
                        INSERT INTO ChiTietMaTran (MaTranId, ChuongId, LoaiCauHoi, MucDo, SoLuongCau, DiemMoiCau)
                        VALUES (@MaTranId, @ChuongId, @LoaiCauHoi, @MucDo, @SoLuongCau, @DiemMoiCau);";
                    await DatabaseHelper.ExecuteNonQueryAsync(sqlCt, conn, trans,
                        new MySqlParameter("@MaTranId", newId),
                        new MySqlParameter("@ChuongId", ct.ChuongId),
                        new MySqlParameter("@LoaiCauHoi", ct.LoaiCauHoi),
                        new MySqlParameter("@MucDo", ct.MucDo),
                        new MySqlParameter("@SoLuongCau", ct.SoLuongCau),
                        new MySqlParameter("@DiemMoiCau", ct.DiemMoiCau));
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

        public async Task CapNhatTrangThaiMaTranAsync(int id, string trangThai)
        {
            string sql = "UPDATE MaTranDe SET TrangThai = @TrangThai WHERE Id = @Id";
            await DatabaseHelper.ExecuteNonQueryAsync(sql,
                new MySqlParameter("@TrangThai", trangThai),
                new MySqlParameter("@Id", id));
        }

        public async Task<List<ThongKeGiangVienDto>> ThongKeTienDoGiangVienAsync(List<int> monIdsDuocPhanCong, int? monHocId = null)
        {
            if (monIdsDuocPhanCong == null || monIdsDuocPhanCong.Count == 0)
            {
                string sqlAllMon = "SELECT Id FROM MonHoc";
                var dtAllMon = await DatabaseHelper.ExecuteDataTableAsync(sqlAllMon);
                monIdsDuocPhanCong = new List<int>();
                foreach (DataRow r in dtAllMon.Rows) monIdsDuocPhanCong.Add(DatabaseHelper.GetValue<int>(r, "Id"));
            }

            if (monIdsDuocPhanCong.Count == 0) return new List<ThongKeGiangVienDto>();

            string monIdsStr = string.Join(",", monIdsDuocPhanCong);

            // Tìm danh sách giảng viên được phân công hoặc có vai trò GV
            string sqlGv = $@"
                SELECT DISTINCT u.* 
                FROM NguoiDung u
                LEFT JOIN VaiTro v ON u.VaiTroId = v.Id
                LEFT JOIN PhanCongMonHoc p ON u.Id = p.NguoiDungId
                WHERE (p.MonHocId IN ({monIdsStr}) AND p.VaiTroMonHoc = 'GiangVien') 
                   OR v.TenVaiTro = 'GV'
                ORDER BY u.HoTen";

            var dtGv = await DatabaseHelper.ExecuteDataTableAsync(sqlGv);

            // Lấy thống kê câu hỏi
            string sqlStats = $@"
                SELECT c.NguoiTaoId, c.TrangThai 
                FROM CauHoi c
                JOIN Chuong ch ON c.ChuongId = ch.Id
                WHERE ch.MonHocId IN ({monIdsStr}) ";

            var pStats = new List<MySqlParameter>();
            if (monHocId.HasValue && monIdsDuocPhanCong.Contains(monHocId.Value))
            {
                sqlStats += " AND ch.MonHocId = @MonHocId ";
                pStats.Add(new MySqlParameter("@MonHocId", monHocId.Value));
            }

            var dtStats = await DatabaseHelper.ExecuteDataTableAsync(sqlStats, pStats.ToArray());

            var result = new List<ThongKeGiangVienDto>();
            foreach (DataRow gvRow in dtGv.Rows)
            {
                int gvId = DatabaseHelper.GetValue<int>(gvRow, "Id");
                string hoTen = DatabaseHelper.GetValue<string>(gvRow, "HoTen") ?? string.Empty;
                string maNv = DatabaseHelper.GetValue<string>(gvRow, "MaNhanVien") ?? string.Empty;

                int tong = 0, daDuyet = 0, choDuyet = 0, tuChoi = 0;
                foreach (DataRow sRow in dtStats.Rows)
                {
                    if (DatabaseHelper.GetValue<int>(sRow, "NguoiTaoId") == gvId)
                    {
                        tong++;
                        string tt = DatabaseHelper.GetValue<string>(sRow, "TrangThai") ?? string.Empty;
                        if (tt == "DaDuyet") daDuyet++;
                        else if (tt == "ChoDuyet") choDuyet++;
                        else if (tt == "TuChoi") tuChoi++;
                    }
                }

                result.Add(new ThongKeGiangVienDto
                {
                    HoTen = hoTen,
                    MaNhanVien = maNv,
                    TongCauTao = tong,
                    DaDuyet = daDuyet,
                    ChoDuyet = choDuyet,
                    TuChoi = tuChoi
                });
            }

            return result;
        }

        public async Task<List<int>> LayMonHocIdsDaTaoMaTranCuaNguoiDungAsync(int userId)
        {
            string sql = "SELECT DISTINCT MonHocId FROM MaTranDe WHERE NguoiTaoId = @UserId";
            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql, new MySqlParameter("@UserId", userId));
            var list = new List<int>();
            foreach (DataRow r in dt.Rows)
            {
                list.Add(DatabaseHelper.GetValue<int>(r, "MonHocId"));
            }
            return list;
        }
    }
}
