using System.Text.RegularExpressions;
using Xunit;

namespace InventarioCPR.Tests;

internal static class ReviewedScript
{
    /// <summary>
    /// Compares a migration with its reviewed SQL. Only the Entity Framework version noted in the history row is ignored:
    /// it changes with each package update, while the reviewed files of applied migrations must not.
    /// </summary>
    public static void AssertSame(string generated, string reviewed) => Assert.Equal(Normalize(generated), Normalize(reviewed));

    private static string Normalize(string sql) =>
        Regex.Replace(sql.Replace("\r\n", "\n").Trim(), @"(VALUES \('\d{14}_\w+', ')\d+(\.\d+)+('\);)", "$1version$3");
}
