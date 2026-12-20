using System.Globalization;
using Aegon.Modules.Bacen.Domain.Messages;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Aegon.Modules.Bacen.Icom;

// Used as {ispb:ispb}: an ISPB has 8 digits, anything else is 404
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
        Convert.ToString(value, CultureInfo.InvariantCulture) is { Length: InboundMessage.IspbLength } ispb &&
        ispb.All(char.IsAsciiDigit);
}
