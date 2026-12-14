// Copyright (c) .NET Foundation. All rights reserved.
// Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Web.Routing;

namespace System.Web.Mvc.Routing
{
    // Attribute route templates are parsed by .NET 10 routing, under the same rules as System.Web.Routing's Route.Url.
    internal static class RouteParser
    {
        public static ParsedRoute Parse(string routeTemplate)
        {
            try
            {
                return new ParsedRoute(RouteTemplateEngine.Parse(routeTemplate).Pattern);
            }
            catch (ArgumentException e) when (e.ParamName == "routeUrl")
            {
                throw new ArgumentException(e.Message.Replace(" (Parameter 'routeUrl')", String.Empty), "routeTemplate", e);
            }
        }
    }
}
