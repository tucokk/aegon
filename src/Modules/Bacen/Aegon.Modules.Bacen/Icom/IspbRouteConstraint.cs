using System.Globalization;
using Aegon.Modules.Bacen.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Aegon.Modules.Bacen.Icom;

// Used as {ispb:ispb}: an ISPB in the ICOM paths has 8 digits, anything else is 404
internal sealed class IspbRouteConstraint : IRouteConstraint
{
    public const string Name = "ispb";

    public bool Match(
        HttpContext? httpContext,
        IRouter? route,
        string routeKey,
        RouteValueDictionary values,
        RouteDirection routeDirection) =>
        values.TryGetValue(routeKey, out object? value) &&
        IsValid(Convert.ToString(value, CultureInfo.InvariantCulture));

    public static bool IsValid(string? ispb) =>
        ispb is { Length: Ispb.Length } && ispb.All(char.IsAsciiDigit);
}
