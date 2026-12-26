from pathlib import Path


def test_scheduled_expiry_is_opt_in_and_bounded():
    workflow = (
        Path(__file__).resolve().parents[3] / ".github/workflows/cr01-daily-expiry.yml"
    ).read_text("utf8")
    for required in (
        "cron: '0 19 * * *'",
        "vars.CAMPUSFIND_CRON_ENABLED == 'true'",
        "permissions: {}",
        "secrets.CRON_SECRET",
        "secrets.RENDER_BASE_URL",
        "curl --fail --max-time 90 --retry 2",
        "X-Cron-Secret: ",
        "/api/v1/internal/cron/expire-reports",
        "--request POST",
    ):
        assert required in workflow
    assert "--location" not in workflow and "pull_request" not in workflow
