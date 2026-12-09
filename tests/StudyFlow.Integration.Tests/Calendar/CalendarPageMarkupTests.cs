using System.Net;

namespace StudyFlow.Integration.Tests.Calendar;

/// <summary>US-11 AC 1, 2, 6, 7, 10: trang /lich co du thanh cong cu, bang chi tiet ngay, xem nhanh, tai va loi; khong dung CDN.</summary>
public sealed class CalendarPageMarkupTests
{
    [Fact]
    public async Task CalendarPage_RendersToolbarDayPanelQuickViewAndVendoredFullCalendar()
    {
        using var factory = new StudyFlowWebFactory();
        using var client = TestSupport.NewClient(factory);

        using var response = await client.GetAsync("/lich");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("id=\"sf-calendar-app\"", html);
        Assert.Contains("data-sf-view=\"dayGridMonth\"", html);
        Assert.Contains("data-sf-view=\"timeGridWeek\"", html);
        Assert.Contains("data-sf-view=\"timeGridDay\"", html);
        Assert.Contains("id=\"sf-cal-today\"", html);
        Assert.Contains("id=\"sf-cal-day-panel\"", html);
        Assert.Contains("Ngày này chưa có lịch", html);
        Assert.Contains("id=\"sf-cal-quickview\"", html);
        Assert.Contains("id=\"sf-cal-error\"", html);
        Assert.Contains("Thử lại", html);
        Assert.Contains("/lib/fullcalendar/index.global.min.js", html);
        Assert.Contains("/lib/fullcalendar/locales/vi.global.min.js", html);
        Assert.Contains("/calendar/calendar.js", html);
        Assert.Contains("/calendar/event-form.js", html);
        Assert.Contains("/subjects/subject-picker.js", html);
        Assert.Contains("/calendar/calendar.css", html);
        Assert.Contains("id=\"sf-event-modal\"", html);
        Assert.Contains("id=\"sf-event-form\"", html);
        Assert.Contains("Tiêu đề (bắt buộc)", html);
        Assert.Contains("id=\"sf-event-allday\"", html);
        Assert.Contains("data-sf-subject-picker", html);
        Assert.Contains("id=\"sf-event-delete-modal\"", html);
        Assert.Contains("Không thể hoàn tác.", html);
        Assert.Contains("id=\"sf-cal-qv-edit\"", html);
        Assert.Contains("id=\"sf-cal-qv-delete\"", html);
        Assert.Contains("id=\"sf-cal-add-btn\"", html);
        Assert.DoesNotContain("cdn.jsdelivr.net", html);
        Assert.DoesNotContain("unpkg.com", html);
    }
}
