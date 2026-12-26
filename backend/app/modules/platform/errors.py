class DomainError(Exception):
    status = 400

    def __init__(
        self,
        detail: str,
        *,
        code: str,
        remaining_attempts: int | None = None,
        retry_after: int | None = None,
    ):
        super().__init__(detail)
        self.code = code
        self.remaining_attempts = remaining_attempts
        self.retry_after = retry_after


class NotFoundError(DomainError):
    status = 404


class ConflictError(DomainError):
    status = 409


class ForbiddenError(DomainError):
    status = 403
