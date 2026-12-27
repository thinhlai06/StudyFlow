from fastapi import FastAPI

from ..domain.vision import PUBLIC_CATEGORIES


def register_catalog(app: FastAPI):
    @app.get("/api/v1/catalog/categories")
    def categories():
        return [
            {
                "code": c.code,
                "name": c.name,
                "sortOrder": c.sort_order,
                "forceBlurFound": c.force_blur_found,
                **(
                    {"visionAvailable": True}
                    if app.state.vision is not None
                    and c.code in PUBLIC_CATEGORIES
                    and not c.force_blur_found
                    else {}
                ),
            }
            for c in app.state.catalog().categories
        ]

    @app.get("/api/v1/catalog/zones")
    def zones():
        return [
            {
                "code": z.code,
                "name": z.name,
                "sortOrder": z.sort_order,
                "adjacentZoneCodes": z.adjacent,
            }
            for z in app.state.catalog().zones
        ]
