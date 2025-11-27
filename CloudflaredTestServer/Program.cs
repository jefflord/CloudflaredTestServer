using System.Net;
using System.Text;

namespace CloudflaredTestServer
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("Starting tiny web endpoint on http://localhost:9685/...");

            using var listener = new HttpListener();
            // Listen on all hostnames; change to "http://localhost:9685/" if preferred
            listener.Prefixes.Add("http://*:9685/");
            try
            {
                listener.Start();
            }
            catch (HttpListenerException ex)
            {
                Console.Error.WriteLine($"Failed to start listener: {ex.Message}");
                Console.Error.WriteLine("On Windows, you may need to reserve the URL: netsh http add urlacl url=http://+:9685/ user=%USERNAME%");
                return;
            }

            Console.WriteLine("Listening. Press Ctrl+C to exit.");

            while (true)
            {
                HttpListenerContext context;
                try
                {
                    context = listener.GetContext();
                }
                catch (HttpListenerException)
                {
                    break;
                }
                catch (ObjectDisposedException)
                {
                    break;
                }

                var request = context.Request;
                var response = context.Response;

                var sb = new StringBuilder();
                sb.AppendLine("Tiny Endpoint: Parameters received.");
                sb.AppendLine($"Method: {request.HttpMethod}");
                sb.AppendLine($"Path: {request.Url?.AbsolutePath}");
                sb.AppendLine("Parameters:");

                var qs = request.QueryString; // NameValueCollection
                if (qs == null || qs.Count == 0)
                {
                    sb.AppendLine("  (none)");
                }
                else
                {
                    foreach (string key in qs.AllKeys)
                    {
                        var value = qs[key];
                        sb.AppendLine($"  {key} = {value}");
                    }
                }

                var buffer = Encoding.UTF8.GetBytes(sb.ToString());
                response.ContentType = "text/plain; charset=utf-8";
                response.ContentEncoding = Encoding.UTF8;
                response.ContentLength64 = buffer.Length;

                try
                {
                    using var output = response.OutputStream;
                    output.Write(buffer, 0, buffer.Length);
                }
                catch
                {
                    // Ignore write errors (e.g., client disconnected)
                }
            }

            listener.Close();
        }
    }
}
