from fastapi import FastAPI


def register_catalog(app: FastAPI):
    @app.get("/api/v1/catalog/categories")
    def categories():
        return [
            {
                "code": c.code,
                "name": c.name,
                "sortOrder": c.sort_order,
                "forceBlurFound": c.force_blur_found,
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
