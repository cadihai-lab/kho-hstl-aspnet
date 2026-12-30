using System.Linq.Expressions;

namespace KhoHstl.NenTang;

/// <summary>Ghép các điều kiện lọc (biểu thức EF) bằng và, hoặc.</summary>
public static class Ghep
{
    private sealed class DoiBien(Expression cu, Expression moi) : ExpressionVisitor
    {
        public override Expression? Visit(Expression? n) => n == cu ? moi : base.Visit(n);
    }

    private static Expression ThayBien(LambdaExpression e, Expression moi) => new DoiBien(e.Parameters[0], moi).Visit(e.Body)!;

    public static Expression<Func<T, bool>> Va<T>(this Expression<Func<T, bool>> a, Expression<Func<T, bool>> b) =>
        Expression.Lambda<Func<T, bool>>(Expression.AndAlso(a.Body, ThayBien(b, a.Parameters[0])), a.Parameters);

    public static Expression<Func<T, bool>> Hoac<T>(this Expression<Func<T, bool>> a, Expression<Func<T, bool>> b) =>
        Expression.Lambda<Func<T, bool>>(Expression.OrElse(a.Body, ThayBien(b, a.Parameters[0])), a.Parameters);

    /// <summary>Điều kiện trên B viết lại cho A qua đường nối A → B.</summary>
    public static Expression<Func<TA, bool>> Qua<TA, TB>(this Expression<Func<TB, bool>> dk, Expression<Func<TA, TB>> noi) =>
        Expression.Lambda<Func<TA, bool>>(ThayBien(dk, noi.Body), noi.Parameters);

    public static Expression<Func<T, bool>> Tat<T>(IEnumerable<Expression<Func<T, bool>>> ds) => ds.Aggregate((a, b) => a.Va(b));
    public static Expression<Func<T, bool>> MotTrong<T>(IEnumerable<Expression<Func<T, bool>>> ds) => ds.Aggregate((a, b) => a.Hoac(b));

    /// <summary>Tổng điểm: mỗi điều kiện đúng cộng thêm số điểm kèm theo.</summary>
    public static Expression<Func<T, int>> TongDiem<T>(IEnumerable<(Expression<Func<T, bool>> Dk, int Diem)> ds)
    {
        var x = Expression.Parameter(typeof(T), "x");
        var e = ds.Select(d => (Expression)Expression.Condition(ThayBien(d.Dk, x), Expression.Constant(d.Diem), Expression.Constant(0)))
            .Aggregate((Expression)Expression.Constant(0), Expression.Add);
        return Expression.Lambda<Func<T, int>>(e, x);
    }
}
