// System.Web.Instrumentation, ported from 4.8 (System.Web/Instrumentation). These live next to HttpContext because
// HttpContext.PageInstrumentation returns one, and System.Web.WebPages finds them through typeof(HttpContext).Assembly.
// With PageInstrumentationService.IsEnabled false (the default) Web Pages never calls a listener, as in 4.8.
#nullable disable
using System.Collections.Generic;
using System.IO;

namespace System.Web.Instrumentation
{
    public class PageExecutionContext
    {
        public bool IsLiteral { get; set; }

        public int Length { get; set; }

        public int StartPosition { get; set; }

        public TextWriter TextWriter { get; set; }

        public string VirtualPath { get; set; }
    }

    public abstract class PageExecutionListener
    {
        public abstract void BeginContext(PageExecutionContext context);

        public abstract void EndContext(PageExecutionContext context);
    }

    public sealed class PageInstrumentationService
    {
        private readonly IList<PageExecutionListener> _executionListeners = new List<PageExecutionListener>();

        public static bool IsEnabled { get; set; }

        public IList<PageExecutionListener> ExecutionListeners => _executionListeners;
    }
}
