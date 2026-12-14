// Copyright (c) .NET Foundation. All rights reserved.
// Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Collections.Generic;
using Microsoft.AspNetCore.Routing.Patterns;

namespace System.Web.Mvc.Routing
{
    // MVC 5's attribute route order, over the template .NET 10 parsed.
    internal static class RoutePrecedence
    {
        // Segments have the following order:
        // 1 - Literal segments
        // 2 - Constrained parameter segments / Multi-part segments
        // 3 - Unconstrained parameter segments
        // 4 - Constrained wildcard parameter segments
        // 5 - Unconstrained wildcard parameter segments
        internal static int ComputeDigit(RoutePatternPathSegment segment, IDictionary<string, object> constraints)
        {
            if (segment.Parts.Count > 1)
            {
                return 2;
            }
            if (segment.Parts[0] is RoutePatternParameterPart parameter)
            {
                int order = parameter.IsCatchAll ? 5 : 3;
                if (constraints != null && constraints.ContainsKey(parameter.Name))
                {
                    order--;
                }
                return order;
            }
            return 1;
        }

        public static decimal Compute(ParsedRoute parsedRoute, IDictionary<string, object> constraints)
        {
            // Each precedence digit corresponds to one decimal place. For example, 3 segments with precedences 2, 1,
            // and 4 results in a combined precedence of 2.14 (decimal).
            decimal precedence = 0;
            uint divisor = 1;
            foreach (var segment in parsedRoute.Pattern.PathSegments)
            {
                precedence += Decimal.Divide(ComputeDigit(segment, constraints), divisor);
                divisor *= 10;
            }
            return precedence;
        }
    }
}
