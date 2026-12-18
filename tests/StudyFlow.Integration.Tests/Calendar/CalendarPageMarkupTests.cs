using System.Net;
using System.Text.RegularExpressions;

namespace StudyFlow.Integration.Tests.Calendar;

/// <summary>US-11 AC 1, 2, 5, 6, 7, 10 va US-12a (#62): trang /lich co du thanh cong cu, bang chi tiet ngay, xem nhanh, tai va loi, cache-busting tai nguyen tinh; khong dung CDN.</summary>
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
        Assert.Contains("data-sf-view=\"timeGridWeek\"", html);
        Assert.Contains("data-sf-view=\"dayGridMonth\"", html);
        Assert.Contains("data-sf-view=\"timeGridDay\"", html);
        Assert.Contains("data-sf-view=\"listWeek\"", html);
        Assert.Contains("id=\"sf-cal-today\"", html);
        Assert.Contains("id=\"sf-cal-drawer-toggle\"", html);
        Assert.Contains("aria-pressed=\"true\"", html);
        Assert.Contains("aria-pressed=\"false\"", html);
        Assert.Contains("data-drawer-open=\"false\"", html);
        Assert.Contains("class=\"sf-segmented sf-cal-views\" role=\"group\"", html);
        Assert.DoesNotContain("role=\"tablist\"", html);
        Assert.DoesNotContain("role=\"tab\"", html);
        Assert.DoesNotContain("aria-selected=", html);
        Assert.Contains("class=\"sf-cal-filter-bar\" id=\"sf-cal-filter-bar\">", html);
        Assert.Contains("id=\"sf-cal-subject-filters\"", html);
        Assert.Contains("id=\"sf-cal-mini-grid\" role=\"group\"", html);
        Assert.DoesNotContain("role=\"grid\"", html);
        Assert.Contains("id=\"sf-cal-day-panel\"", html);
        Assert.Contains("Ngày này chưa có lịch", html);
        Assert.Contains("id=\"sf-cal-quickview\" role=\"dialog\"", html);
        Assert.Contains("id=\"sf-cal-qv-close\"", html);
        Assert.Contains("id=\"sf-event-overlap-warning\"", html);
        Assert.Contains("id=\"sf-cal-error\"", html);
        Assert.Contains("Thử lại", html);
        Assert.DoesNotContain("sf-page-subtitle", html);
        Assert.DoesNotContain("sf-cal-toolbar\"", html);
        Assert.Contains("sf-cal-filter-hint", html);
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

    [Fact]
    public async Task CalendarPage_AppendsCacheBustingVersionToCalendarAssets()
    {
        using var factory = new StudyFlowWebFactory();
        using var client = TestSupport.NewClient(factory);

        using var response = await client.GetAsync("/lich");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Matches(new Regex(@"/calendar/calendar\.css\?v=[A-Za-z0-9_-]+"), html);
        Assert.Matches(new Regex(@"/calendar/calendar\.js\?v=[A-Za-z0-9_-]+"), html);
        Assert.Matches(new Regex(@"/calendar/event-form\.js\?v=[A-Za-z0-9_-]+"), html);
        Assert.Matches(new Regex(@"/lib/fullcalendar/index\.global\.min\.js\?v=[A-Za-z0-9_-]+"), html);
        Assert.Matches(new Regex(@"/lib/fullcalendar/locales/vi\.global\.min\.js\?v=[A-Za-z0-9_-]+"), html);
    }

    [Fact]
    public async Task CalendarStyles_UseSingleLineMonthPillsAndCollapsible280pxDrawer()
    {
        using var factory = new StudyFlowWebFactory();
        using var client = factory.CreateClient();

        using var cssResponse = await client.GetAsync("/calendar/calendar.css");
        var css = await cssResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, cssResponse.StatusCode);
        Assert.Contains("var(--sf-", css, StringComparison.Ordinal);
        Assert.Contains(".fc-daygrid-event", css, StringComparison.Ordinal);
        Assert.Contains("text-overflow: ellipsis", css, StringComparison.Ordinal);
        Assert.Contains("white-space: nowrap", css, StringComparison.Ordinal);
        Assert.Contains("minmax(0, 1fr) 280px", css, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CalendarScripts_SyncSelectedDateOnHeaderAddAndAfterSave_WithoutUnsafeDomApis()
    {
        using var factory = new StudyFlowWebFactory();
        using var client = factory.CreateClient();

        using var calResponse = await client.GetAsync("/calendar/calendar.js");
        using var formResponse = await client.GetAsync("/calendar/event-form.js");
        var calJs = await calResponse.Content.ReadAsStringAsync();
        var formJs = await formResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, calResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, formResponse.StatusCode);

        Assert.Contains("getDefaultCreateDateKey", calJs, StringComparison.Ordinal);
        Assert.Contains("focusDate", calJs, StringComparison.Ordinal);
        Assert.Contains("getDefaultCreateDateKey", formJs, StringComparison.Ordinal);
        Assert.Contains("focusDate", formJs, StringComparison.Ordinal);

        foreach (var js in new[] { calJs, formJs })
        {
            Assert.Contains("textContent", js, StringComparison.Ordinal);
            Assert.DoesNotContain("innerHTML", js, StringComparison.Ordinal);
            Assert.DoesNotContain("document.write", js, StringComparison.Ordinal);
            Assert.DoesNotContain("confirm(", js, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task CalendarStyles_ApplyTokensDirectlyOnFullCalendarRoot_AndHighContrastRetryButton()
    {
        using var factory = new StudyFlowWebFactory();
        using var client = TestSupport.NewClient(factory);

        using var pageResponse = await client.GetAsync("/lich");
        using var cssResponse = await client.GetAsync("/calendar/calendar.css");
        var html = await pageResponse.Content.ReadAsStringAsync();
        var css = await cssResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, pageResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, cssResponse.StatusCode);

        Assert.Contains("#sf-cal-root.fc", css, StringComparison.Ordinal);
        Assert.DoesNotContain("#sf-cal-root .fc {", css, StringComparison.Ordinal);
        Assert.DoesNotContain("#sf-cal-root .fc{", css, StringComparison.Ordinal);
        Assert.Contains("--fc-list-event-hover-bg-color: var(--sf-surface-alt)", css, StringComparison.Ordinal);
        Assert.Contains("--bs-btn-active-bg: var(--sf-surface-alt)", css, StringComparison.Ordinal);
        Assert.Contains("--bs-btn-active-color: var(--sf-danger-text)", css, StringComparison.Ordinal);
        Assert.Contains(".sf-cal-retry-btn:active", css, StringComparison.Ordinal);
        Assert.Contains("var(--sf-danger-text)", css, StringComparison.Ordinal);
        Assert.Contains("class=\"btn btn-sm sf-cal-retry-btn\" id=\"sf-cal-retry\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("btn-outline-danger btn-sm sf-cal-retry-btn", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CalendarScript_AlwaysShowsVietnameseLoadError_AndNeverExposesRawErrorMessage()
    {
        using var factory = new StudyFlowWebFactory();
        using var client = factory.CreateClient();

        using var calResponse = await client.GetAsync("/calendar/calendar.js");
        var calJs = await calResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, calResponse.StatusCode);
        Assert.DoesNotContain("err.message", calJs, StringComparison.Ordinal);
        Assert.Contains("Không có kết nối mạng.", calJs, StringComparison.Ordinal);
        Assert.Contains("Không kết nối được tới máy chủ.", calJs, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Us12b_CalendarPage_IncludesVersionedDragScript_QuickViewOverlapNotice_AndWarningStyles()
    {
        using var factory = new StudyFlowWebFactory();
        using var client = TestSupport.NewClient(factory);

        using var pageResponse = await client.GetAsync("/lich");
        using var cssResponse = await client.GetAsync("/calendar/calendar.css");
        var html = await pageResponse.Content.ReadAsStringAsync();
        var css = await cssResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, pageResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, cssResponse.StatusCode);

        Assert.Matches(new Regex(@"/calendar/event-drag\.js\?v=[A-Za-z0-9_-]+"), html);
        Assert.Contains("id=\"sf-cal-qv-overlap\"", html, StringComparison.Ordinal);
        Assert.Contains("Trùng giờ", html, StringComparison.Ordinal);
        Assert.Contains("bi-exclamation-triangle", html, StringComparison.Ordinal);
        Assert.Contains(".sf-cal-event--overlap", css, StringComparison.Ordinal);
        Assert.Contains("var(--sf-warning", css, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Us12b_EventDragScript_UsesGetThenPut_RevertsOnFailure_AndWarnsOnOverlap()
    {
        using var factory = new StudyFlowWebFactory();
        using var client = factory.CreateClient();

        using var calResponse = await client.GetAsync("/calendar/calendar.js");
        using var dragResponse = await client.GetAsync("/calendar/event-drag.js");
        using var formResponse = await client.GetAsync("/calendar/event-form.js");
        var calJs = await calResponse.Content.ReadAsStringAsync();
        var dragJs = await dragResponse.Content.ReadAsStringAsync();
        var formJs = await formResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, calResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, dragResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, formResponse.StatusCode);

        Assert.Contains("editable: true", calJs, StringComparison.Ordinal);
        Assert.Contains("eventDrop", calJs, StringComparison.Ordinal);
        Assert.Contains("eventResize", calJs, StringComparison.Ordinal);

        Assert.Contains("method: 'GET'", dragJs, StringComparison.Ordinal);
        Assert.Contains("method: 'PUT'", dragJs, StringComparison.Ordinal);
        Assert.Contains(".revert()", dragJs, StringComparison.Ordinal);
        Assert.Contains("Đã lưu, có trùng giờ", dragJs, StringComparison.Ordinal);
        Assert.Contains("Đã lưu, có trùng giờ", formJs, StringComparison.Ordinal);

        Assert.DoesNotContain("innerHTML", dragJs, StringComparison.Ordinal);
        Assert.DoesNotContain("document.write", dragJs, StringComparison.Ordinal);
        Assert.DoesNotContain("confirm(", dragJs, StringComparison.Ordinal);
        Assert.DoesNotContain("err.message", dragJs, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Ui03_CalendarStylesAndScripts_EnforceSingleRowToolbarDrawerBreakpointNoSideTabShortcutsAndSmartForm()
    {
        using var factory = new StudyFlowWebFactory();
        using var client = factory.CreateClient();

        using var cssResponse = await client.GetAsync("/calendar/calendar.css");
        using var calResponse = await client.GetAsync("/calendar/calendar.js");
        using var formResponse = await client.GetAsync("/calendar/event-form.js");
        var css = await cssResponse.Content.ReadAsStringAsync();
        var calJs = await calResponse.Content.ReadAsStringAsync();
        var formJs = await formResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, cssResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, calResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, formResponse.StatusCode);

        Assert.Contains("min-width: 1024px", css, StringComparison.Ordinal);
        Assert.Contains("flex-wrap: nowrap", css, StringComparison.Ordinal);
        Assert.Contains("min-width: 1200px", css, StringComparison.Ordinal);
        Assert.Contains("max-width: 1199.98px", css, StringComparison.Ordinal);
        Assert.Contains(".fc-timegrid-event", css, StringComparison.Ordinal);
        Assert.Contains("overflow: hidden", css, StringComparison.Ordinal);
        Assert.Contains("text-overflow: ellipsis", css, StringComparison.Ordinal);
        Assert.Contains("white-space: nowrap", css, StringComparison.Ordinal);
        Assert.Contains(".fc-scroller", css, StringComparison.Ordinal);
        Assert.Contains(".sf-cal-mini-nav-btn", css, StringComparison.Ordinal);
        Assert.Contains("width: 40px", css, StringComparison.Ordinal);
        Assert.Contains("height: 40px", css, StringComparison.Ordinal);
        Assert.DoesNotContain("border-left:", css, StringComparison.Ordinal);
        Assert.DoesNotContain("inset ", css, StringComparison.Ordinal);

        Assert.Contains("slotEventOverlap: false", calJs, StringComparison.Ordinal);
        Assert.Contains("ArrowLeft", calJs, StringComparison.Ordinal);
        Assert.Contains("ArrowRight", calJs, StringComparison.Ordinal);
        Assert.Contains("aria-pressed", calJs, StringComparison.Ordinal);
        Assert.Contains("window.innerWidth >= 1200", calJs, StringComparison.Ordinal);
        Assert.Contains("getLoadedOccurrences", calJs, StringComparison.Ordinal);
        Assert.DoesNotContain("aria-selected", calJs, StringComparison.Ordinal);

        Assert.Contains("URLSearchParams", formJs, StringComparison.Ordinal);
        Assert.Contains("replaceState", formJs, StringComparison.Ordinal);
        Assert.Contains("sf-event-overlap-warning", formJs, StringComparison.Ordinal);
        Assert.Contains("lastTimedDurationMs", formJs, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Us14_CalendarPage_IncludesRecurrenceControls_RepeatIconTemplate_AndSeriesNotice()
    {
        using var factory = new StudyFlowWebFactory();
        using var client = TestSupport.NewClient(factory);

        using var pageResponse = await client.GetAsync("/lich");
        using var dragResponse = await client.GetAsync("/calendar/event-drag.js");
        var html = await pageResponse.Content.ReadAsStringAsync();
        var dragJs = await dragResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, pageResponse.StatusCode);
        Assert.Contains("data-sf-repeat-mode=\"none\"", html, StringComparison.Ordinal);
        Assert.Contains("data-sf-repeat-mode=\"weekly\"", html, StringComparison.Ordinal);
        foreach (var day in new[] { "MO", "TU", "WE", "TH", "FR", "SA", "SU" })
        {
            Assert.Contains($"data-sf-byday=\"{day}\"", html, StringComparison.Ordinal);
        }

        Assert.Contains("id=\"sf-event-repeat-until\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-event-repeat-count\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-cal-repeat-icon-tpl\"", html, StringComparison.Ordinal);
        Assert.Contains("bi-arrow-repeat", html, StringComparison.Ordinal);
        Assert.Contains("Sửa hoặc xóa sẽ áp dụng cho toàn bộ chuỗi lặp", html, StringComparison.Ordinal);
        var htmlWithoutIcons = Regex.Replace(html, @"<i\b[^>]*>", string.Empty);
        Assert.DoesNotContain("style=\"", htmlWithoutIcons, StringComparison.Ordinal);
        Assert.Contains("Đã cập nhật giờ cho cả chuỗi lặp", dragJs, StringComparison.Ordinal);
    }
}
