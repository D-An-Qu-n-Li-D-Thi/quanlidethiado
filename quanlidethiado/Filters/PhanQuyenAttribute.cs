using System;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using BUS;

namespace quanlidethiado.Filters
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class PhanQuyenAttribute : ActionFilterAttribute
    {
        private readonly string[] _vaiTroChoPhep;

        public PhanQuyenAttribute(params string[] vaiTroChoPhep)
        {
            _vaiTroChoPhep = vaiTroChoPhep;
        }

        public override void OnActionExecuting(ActionExecutingContext context)
        {
            var session = context.HttpContext.Session;
            var userId = session.GetInt32("UserId");
            var vaiTro = session.GetString("VaiTro");

            if (!userId.HasValue || string.IsNullOrEmpty(vaiTro))
            {
                context.Result = new RedirectToActionResult("Login", "Account", null);
                return;
            }

            int timeoutPhut = 60;
            var danhMucBUS = context.HttpContext.RequestServices.GetService<IDanhMucBUS>();
            if (danhMucBUS != null)
            {
                try
                {
                    var cfg = danhMucBUS.LayCauHinhTheoMaAsync("THOI_GIAN_PHIEN_PHUT").GetAwaiter().GetResult();
                    if (cfg != null && int.TryParse(cfg.GiaTri, out int val) && val > 0)
                        timeoutPhut = val;
                }
                catch
                {
                }
            }

            var lastActivityStr = session.GetString("LastActivity");
            if (!string.IsNullOrEmpty(lastActivityStr) && DateTime.TryParse(lastActivityStr, out DateTime lastActivity))
            {
                if ((DateTime.Now - lastActivity).TotalMinutes > timeoutPhut)
                {
                    session.Clear();
                    context.Result = new RedirectToActionResult("Login", "Account", null);
                    return;
                }
            }
            session.SetString("LastActivity", DateTime.Now.ToString("O"));

            if (_vaiTroChoPhep.Length > 0 && !_vaiTroChoPhep.Contains(vaiTro))
            {
                context.Result = new RedirectToActionResult("AccessDenied", "Account", null);
                return;
            }

            base.OnActionExecuting(context);
        }
    }
}
