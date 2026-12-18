using System.Net;
using System.Text.RegularExpressions;
using Duyan.Data;
using Duyan.Models;
using Duyan.Tests.Utils;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace Duyan.Tests.Tests;

public abstract class HotelTestBase
{
    protected SuiteHost _host => SuiteEnvironment.Host;
    protected HttpClient _client = null!;
    protected string _token = null!;
    protected static string Today => DateTime.Today.ToString("yyyy-MM-dd");
    protected static string Tomorrow => DateTime.Today.AddDays(1).ToString("yyyy-MM-dd");
    protected static string Future => DateTime.Today.AddDays(90).ToString("yyyy-MM-dd");
    protected static string FutureOut => DateTime.Today.AddDays(92).ToString("yyyy-MM-dd");

    [SetUp]
    public async Task StartTest()
    {
        _host.BeginTest();
        _client = _host.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false, HandleCookies = true, BaseAddress = new Uri("https://localhost")
        });
        var html = await _client.GetStringAsync("/Account/Login");
        var match = Regex.Match(html, @"<input[^>]*name=""__RequestVerificationToken""[^>]*value=""([^""]+)""");
        Assert.That(match.Success, Is.True, "The login form must contain a request token.");
        _token = WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    [TearDown]
    public void EndTest()
    {
        _client?.Dispose();
        _host.EndTest();
    }

    protected async Task<HttpResponseMessage> Post(string path, params (string Key, string Value)[] fields)
    {
        var data = fields.ToDictionary(x => x.Key, x => x.Value);
        data["__RequestVerificationToken"] = _token;
        return await _client.PostAsync(path, new FormUrlEncodedContent(data));
    }

    protected static void Redirect(HttpResponseMessage response, string destination)
    {
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        if (destination == "/")
            Assert.That(response.Headers.Location?.ToString(), Is.EqualTo("/"));
        else
            Assert.That(response.Headers.Location?.ToString(), Does.Contain(destination));
    }

    protected T Read<T>(Func<ApplicationDbContext, T> query)
    {
        using var db = _host.OpenDb();
        return query(db);
    }

    protected async Task Login(bool admin = false)
    {
        var response = await Post("/Account/Login", ("Username", admin ? "admin" : "manager"),
            ("Password", SuiteHost.Password));
        Redirect(response, admin ? "/PlatformAdmin/Dashboard" : "/HotelManager/Dashboard");
    }

    protected async Task LoginAsStaff()
    {
        using (var db = _host.OpenDb())
        {
            db.User.Single(u => u.User_id == 2).role_id = Roles.HotelStaffId;
            db.SaveChanges();
        }
        var response = await Post("/Account/Login", ("Username", "manager"), ("Password", SuiteHost.Password));
        Redirect(response, "/HotelStaff/Hotel_Staff");
    }

    protected async Task<string> Follow(HttpResponseMessage response, string destination)
    {
        Redirect(response, destination);
        return await _client.GetStringAsync(response.Headers.Location!);
    }

    protected static void AssertStat(string html, string label, string value)
    {
        var pattern = @"class=""(?:hd-label|text-muted small)""[^>]*>\s*" +
            Regex.Escape(label) + @"\s*</[^>]+>\s*<[^>]+class=""(?:stat-value|hd-mini-value)""[^>]*>\s*" +
            Regex.Escape(value) + @"\s*</";
        Assert.That(Regex.IsMatch(html, pattern), Is.True, $"Expected {label} to display {value}.");
    }
    protected Task<HttpResponseMessage> Book(string checkIn, string checkOut, string name = "Test") =>
        Post("/Reservation/Create", ("HotelId", "1"), ("RoomTypeId", "1"),
            ("CheckIn", checkIn), ("CheckOut", checkOut), ("FirstName", name),
            ("LastName", "Guest"), ("Email", name == "Test" ? "guest@example.test" : name.ToLowerInvariant() + "@example.test"),
            ("ContactNumber", "09171234567"));

    protected Task<HttpResponseMessage> CheckIn() =>
        Post("/CheckIn/Create", ("reservation_id", "1"), ("address", "Test address"));

    protected Task<HttpResponseMessage> CheckOut() =>
        Post("/CheckOut/Create", ("ReservationId", "1"), ("Received", "10000"),
            ("AdditionalCharges", "0"), ("PaymentMethodId", "1"));

    protected Task<HttpResponseMessage> EditHotel(string status, string manager) =>
        Post("/Hotel/Edit", ("Hotel_id", "1"), ("Hotel_name", "Suite Hotel"),
            ("Address", "1 Test Street"), ("City", "Test City"), ("Contact_number", "09171234567"),
            ("Hotel_Email", "hotel@example.test"), ("Check_in_time", "14:00:00"),
            ("Check_out_time", "12:00:00"), ("Status", status), ("User_id", manager));

    protected Task<HttpResponseMessage> CreateHotel(string name) =>
        Post("/Hotel/Create", ("Hotel_name", name), ("Address", "1 Test Street"),
            ("City", "Test City"), ("Contact_number", "09171234567"),
            ("Hotel_Email", "new@example.test"), ("Check_in_time", "14:00:00"),
            ("Check_out_time", "12:00:00"));

}


