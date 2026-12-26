class DomainError(Exception):
    status = 400

    def __init__(self, detail: str, *, code: str):
        super().__init__(detail)
        self.code = code


class NotFoundError(DomainError):
    status = 404


class ConflictError(DomainError):
    status = 409


class ForbiddenError(DomainError):
    status = 403
