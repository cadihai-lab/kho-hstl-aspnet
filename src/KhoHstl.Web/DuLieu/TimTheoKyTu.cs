using System.Linq.Expressions;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace KhoHstl.DuLieu;

/// <summary>Bảng xếp chữ tiếng Việt coi "nh", "th", "kh"... là MỘT chữ, nên LIKE '%THAN%' không thấy THANH. Mọi phép tìm một phần chữ
/// (Contains, StartsWith, EndsWith trên cột) vì vậy so theo từng ký tự; xếp thứ tự và so bằng vẫn theo tiếng Việt.</summary>
public sealed class TimTheoKyTu : IQueryExpressionInterceptor
{
    public static readonly TimTheoKyTu Chung = new();
    public const string THEO_KY_TU = "Latin1_General_100_BIN2";

    public Expression QueryCompilationStarting(Expression e, QueryExpressionEventData d) => new Doi().Visit(e);

    private sealed class Doi : ExpressionVisitor
    {
        private static readonly MethodInfo Collate = typeof(RelationalDbFunctionsExtensions).GetMethod(nameof(RelationalDbFunctionsExtensions.Collate))!.MakeGenericMethod(typeof(string));

        protected override Expression VisitMethodCall(MethodCallExpression m)
        {
            if (m.Method.DeclaringType != typeof(string) || m.Object is not { } cot || m.Arguments is not [{ } chu] || chu.Type != typeof(string)
                || m.Method.Name is not ("Contains" or "StartsWith" or "EndsWith") || !CoCot.Tim(cot)) return base.VisitMethodCall(m);
            return Expression.Call(Expression.Call(Collate, Expression.Constant(EF.Functions), Visit(cot), Expression.Constant(THEO_KY_TU)), m.Method, Visit(chu));
        }
    }

    private sealed class CoCot : ExpressionVisitor
    {
        private bool _co;
        public static bool Tim(Expression e) { var x = new CoCot(); x.Visit(e); return x._co; }
        protected override Expression VisitParameter(ParameterExpression p) { _co = true; return p; }
    }
}
