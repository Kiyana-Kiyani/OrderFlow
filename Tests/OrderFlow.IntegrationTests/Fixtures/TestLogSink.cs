using Serilog.Core;
using Serilog.Events;
using System.Collections.Concurrent;

namespace OrderFlow.IntegrationTests.Fixtures
{

    public class TestLogSink : ILogEventSink
    {
        private readonly ConcurrentQueue<LogEvent> _events = new();

        public void Emit(LogEvent logEvent) => _events.Enqueue(logEvent);

        public IEnumerable<string> RenderedEvents() =>
            _events.Select(e => e.RenderMessage() + " " + string.Join(" ", e.Properties.Values.Select(v => v.ToString())));
    }
}
