using System;
using System.Collections.Concurrent;

namespace BUS
{
    public interface ILoginLockoutService
    {
        (bool IsLocked, TimeSpan? RemainingTime) KiemTraKhoa(string username);
        (int FailedCount, bool IsNowLocked) GhiNhanDangNhapSai(string username);
        void ResetDangNhapSai(string username);
    }

    public class LoginLockoutService : ILoginLockoutService
    {
        private class AccountLockInfo
        {
            public int FailedCount { get; set; } = 0;
            public DateTime? LockoutUntil { get; set; } = null;
        }

        private static readonly ConcurrentDictionary<string, AccountLockInfo> _lockouts = new(StringComparer.OrdinalIgnoreCase);
        private const int MaxFailedAttempts = 5;
        private const int LockoutMinutes = 10;

        public (bool IsLocked, TimeSpan? RemainingTime) KiemTraKhoa(string username)
        {
            if (string.IsNullOrWhiteSpace(username)) return (false, null);

            if (_lockouts.TryGetValue(username.Trim(), out var info))
            {
                if (info.LockoutUntil.HasValue)
                {
                    if (DateTime.Now < info.LockoutUntil.Value)
                    {
                        var remaining = info.LockoutUntil.Value - DateTime.Now;
                        return (true, remaining);
                    }
                    else
                    {
                        info.LockoutUntil = null;
                        info.FailedCount = 0;
                    }
                }
            }

            return (false, null);
        }

        public (int FailedCount, bool IsNowLocked) GhiNhanDangNhapSai(string username)
        {
            if (string.IsNullOrWhiteSpace(username)) return (0, false);

            var key = username.Trim();
            var info = _lockouts.GetOrAdd(key, _ => new AccountLockInfo());

            if (info.LockoutUntil.HasValue && DateTime.Now < info.LockoutUntil.Value)
            {
                return (info.FailedCount, true);
            }

            info.FailedCount++;

            if (info.FailedCount >= MaxFailedAttempts)
            {
                info.LockoutUntil = DateTime.Now.AddMinutes(LockoutMinutes);
                return (info.FailedCount, true);
            }

            return (info.FailedCount, false);
        }

        public void ResetDangNhapSai(string username)
        {
            if (string.IsNullOrWhiteSpace(username)) return;

            var key = username.Trim();
            if (_lockouts.TryGetValue(key, out var info))
            {
                info.FailedCount = 0;
                info.LockoutUntil = null;
            }
        }
    }
}
