// Copyright (c) .NET Foundation. All rights reserved.
// Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Diagnostics.Contracts;
using Microsoft.AspNetCore.Routing.Patterns;

namespace System.Web.Mvc.Routing
{
    // An attribute route's template, as .NET 10 routing parsed it.
    internal class ParsedRoute
    {
        public ParsedRoute(RoutePattern pattern)
        {
            Contract.Assert(pattern != null);
            Pattern = pattern;
        }

        public RoutePattern Pattern { get; private set; }
    }
}
