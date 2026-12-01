using Common;
using HtmlAgilityPack;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace Parser
{
    public class Program
    {
        static string latestJson = "[]";

        static void Main()
        {
            CultureInfo ru = new CultureInfo("ru-RU");
            Trace.Listeners.Add(new TextWriterTraceListener("log_text.txt"));
            Trace.AutoFlush = true;

            Console.WriteLine("Введите период обновления");
            int second = int.Parse(Console.ReadLine());

            Console.WriteLine("Введите месяц и год за которые получить новости (MM:yyyy)");
            DateTime Date = DateTime.ParseExact(Console.ReadLine(), "MM.yyyy", null);

            HttpClient client = new HttpClient();

            Task.Run(() =>
            {
                TcpListener server = new TcpListener(IPAddress.Any, 5000);
                server.Start();

                while (true)
                {
                    using TcpClient tcpClient = server.AcceptTcpClient();
                    using NetworkStream stream = tcpClient.GetStream();

                    byte[] data = Encoding.UTF8.GetBytes(latestJson);
                    stream.Write(data, 0, data.Length);
                }
            });
            while (true)
            {

                HttpResponseMessage response = client.GetAsync("https://pstu.ru/media/news/").Result;
                string html = response.Content.ReadAsStringAsync().Result;

                Trace.WriteLine("Status: " + response.StatusCode);
                Trace.WriteLine("Content: " + html);

                HtmlDocument doc = new HtmlDocument();
                doc.LoadHtml(html);

                var cards = doc.DocumentNode.SelectNodes("//div[contains(@class, 'card-media')]");
                List<NewsItem> newsList = new List<NewsItem>();
                foreach (var card in cards)
                {
                    var linkNode = card.SelectSingleNode(".//a[contains(@class, 'card-media__wrap')]");
                    var titleNode = card.SelectSingleNode(".//div[contains(@class, 'card-media__title')]");
                    var dateNode = card.SelectSingleNode(".//div[contains(@class, 'date date--small')]");

                    if (linkNode == null || titleNode == null || dateNode == null)
                        continue;

                    string link = "https://pstu.ru" + linkNode.GetAttributeValue("href", "");
                    string title = titleNode.InnerText.Trim();
                    string dateText = dateNode.InnerText.Trim();
                    DateTime newsDate = DateTime.Parse(dateText, ru);

                    if (newsDate.Month != Date.Month || newsDate.Year != Date.Year)
                        continue;

                    newsList.Add(new NewsItem(title, newsDate, link));

                    Console.WriteLine($"{newsDate:dd.MM.yyyy} | {title} | {link}");
                }

                latestJson = JsonSerializer.Serialize(newsList);
                Thread.Sleep(second * 1000);
            }
        }
    }
}