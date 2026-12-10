using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Web;
using System.Web.Hosting;
using System.Web.UI;
using System.Web.UI.WebControls;
using AnmolDristi.ITSM.UI;

namespace AnmolDristi.ITSM.InvalidRequestTests
{
    // Code-behind for TicketProbe.aspx. Page_Error is identical to
    // TicketDetail's; the dropdown is bound on GET and restored from
    // ViewState on postback, as TicketDetail binds ddlReassignTo.
    public class ProbePage : Page
    {
        private static int _handlerRuns;

        protected DropDownList ddlReassignTo;
        protected TextBox txtComment;

        internal static int HandlerRuns
        {
            get { return Volatile.Read(ref _handlerRuns); }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                int ticketId;
                int.TryParse(Request.QueryString["id"], out ticketId);
                ddlReassignTo.Items.Add(new ListItem("Eligible agent", "AHO523"));
            }
        }

        protected void Page_Error(object sender, EventArgs e)
        {
            ItsmInvalidRequest.TryWriteRejection(Context, "TicketProbe", "PROBE1");
        }

        protected void btnReassign_Click(object sender, EventArgs e)
        {
            Interlocked.Increment(ref _handlerRuns);
        }

        protected void btnFault_Click(object sender, EventArgs e)
        {
            throw new InvalidOperationException("Programming error probe.");
        }
    }

    public sealed class ProbeHost : MarshalByRefObject
    {
        private static readonly ProbeTraceListener Listener = new ProbeTraceListener();

        public ProbeHost()
        {
            if (!Trace.Listeners.Contains(Listener))
            {
                Trace.Listeners.Add(Listener);
            }
        }

        public int HandlerRuns
        {
            get { return ProbePage.HandlerRuns; }
        }

        public string TraceText
        {
            get { return Listener.Text; }
        }

        // Returns the status code and the response body.
        public string[] Send(string verb, string query, string formBody)
        {
            var output = new StringWriter();
            var request = new ProbeWorkerRequest(
                "TicketProbe.aspx",
                query ?? string.Empty,
                output,
                verb,
                formBody == null ? null : Encoding.ASCII.GetBytes(formBody));
            HttpRuntime.ProcessRequest(request);
            if (!request.Done.WaitOne(TimeSpan.FromSeconds(60)))
            {
                return new[] { "0", "timeout" };
            }

            return new[] { request.Status.ToString(), output.ToString() };
        }

        public override object InitializeLifetimeService()
        {
            return null;
        }
    }

    internal sealed class ProbeWorkerRequest : SimpleWorkerRequest
    {
        private readonly string _verb;
        private readonly byte[] _body;

        internal ProbeWorkerRequest(string page, string query, TextWriter output, string verb, byte[] body)
            : base(page, query, output)
        {
            _verb = verb;
            _body = body;
            Status = 200;
            Done = new ManualResetEvent(false);
        }

        internal int Status { get; private set; }

        internal ManualResetEvent Done { get; private set; }

        public override string GetHttpVerbName()
        {
            return _verb;
        }

        public override string GetKnownRequestHeader(int index)
        {
            if (_body != null && index == HeaderContentType)
            {
                return "application/x-www-form-urlencoded";
            }

            if (_body != null && index == HeaderContentLength)
            {
                return _body.Length.ToString();
            }

            return base.GetKnownRequestHeader(index);
        }

        public override byte[] GetPreloadedEntityBody()
        {
            return _body;
        }

        public override int GetPreloadedEntityBodyLength()
        {
            return _body == null ? 0 : _body.Length;
        }

        public override bool IsEntireEntityBodyIsPreloaded()
        {
            return true;
        }

        public override void SendStatus(int statusCode, string statusDescription)
        {
            Status = statusCode;
            base.SendStatus(statusCode, statusDescription);
        }

        public override void EndOfRequest()
        {
            base.EndOfRequest();
            Done.Set();
        }
    }

    internal sealed class ProbeTraceListener : TraceListener
    {
        private readonly StringBuilder _text = new StringBuilder();

        internal string Text
        {
            get
            {
                lock (_text)
                {
                    return _text.ToString();
                }
            }
        }

        public override void Write(string message)
        {
            lock (_text)
            {
                _text.Append(message);
            }
        }

        public override void WriteLine(string message)
        {
            lock (_text)
            {
                _text.AppendLine(message);
            }
        }
    }

    internal static class ProbeSite
    {
        private const string PageMarkup =
            "<%@ Page Language=\"C#\" AutoEventWireup=\"true\" EnableEventValidation=\"true\""
            + " Inherits=\"AnmolDristi.ITSM.InvalidRequestTests.ProbePage\" %>\r\n"
            + "<!DOCTYPE html><html><body><form id=\"form1\" runat=\"server\">\r\n"
            + "<asp:DropDownList ID=\"ddlReassignTo\" runat=\"server\" AppendDataBoundItems=\"true\">"
            + "<asp:ListItem Text=\"-- Select Agent --\" Value=\"\" /></asp:DropDownList>\r\n"
            + "<asp:TextBox ID=\"txtComment\" runat=\"server\" />\r\n"
            + "<asp:Button ID=\"btnReassign\" runat=\"server\" Text=\"Reassign\" OnClick=\"btnReassign_Click\" />\r\n"
            + "<asp:Button ID=\"btnFault\" runat=\"server\" Text=\"Fault\" OnClick=\"btnFault_Click\" />\r\n"
            + "</form></body></html>\r\n";

        // customErrors Off mirrors the Appsuat condition recorded for G-18.
        internal static ProbeHost Create(string mode, string httpRuntimeElement, out string physicalPath)
        {
            physicalPath = Path.Combine(Path.GetTempPath(), "itsm-g18-pipeline", mode);
            if (Directory.Exists(physicalPath))
            {
                Directory.Delete(physicalPath, true);
            }

            var bin = Directory.CreateDirectory(Path.Combine(physicalPath, "bin")).FullName;
            var compileTemp = Directory.CreateDirectory(Path.Combine(physicalPath, "_compile")).FullName;
            File.Copy(
                typeof(ProbeHost).Assembly.Location,
                Path.Combine(bin, typeof(ProbeHost).Assembly.GetName().Name + ".dll"));
            File.WriteAllText(Path.Combine(physicalPath, "TicketProbe.aspx"), PageMarkup);
            File.WriteAllText(
                Path.Combine(physicalPath, "web.config"),
                "<?xml version=\"1.0\"?><configuration><system.web>"
                + "<compilation debug=\"false\" targetFramework=\"4.8\" tempDirectory=\""
                + SecurityElementEscape(compileTemp) + "\" />"
                + httpRuntimeElement
                + "<customErrors mode=\"Off\" />"
                + "<healthMonitoring enabled=\"false\" />"
                + "</system.web></configuration>");

            return (ProbeHost)ApplicationHost.CreateApplicationHost(typeof(ProbeHost), "/", physicalPath);
        }

        private static string SecurityElementEscape(string value)
        {
            return System.Security.SecurityElement.Escape(value);
        }
    }
}
