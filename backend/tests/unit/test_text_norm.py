from uuid import uuid4

from app.modules.platform import ports


def test_vietnamese_search_normalizes_both_forms():
    assert ports.normalize_vietnamese_ascii("Đồ Đỏ") == "do do"
    assert ports.normalize_vietnamese_ascii("đe\u0300n PIN 01") == "den pin 01"
    assert ports.tokenize_vietnamese("Ví, ĐE\u0309N  12!") == ["ví", "đẻn", "12"]
    assert ports.tokenize_vietnamese("") == []


def test_bus_delivers_only_matching_events_in_order():
    from app.modules.platform.events import DomainEventBus

    event = ports.ReportPublishedEvent(uuid4())
    bus = DomainEventBus()
    events = []
    bus.subscribe(ports.ReportPublishedEvent, events.append)
    bus.subscribe(ports.ReportPublishedEvent, lambda _: events.append("second"))
    bus.publish(ports.LostReportResolvedEvent(uuid4()))
    assert events == []
    bus.publish(event)
    assert events == [event, "second"]
