# syntax=docker/dockerfile:1
# Build context: THU MUC GOC cua repo (xem docker-compose.yml va job docker-build trong CI).
#   docker build -f ci-cd/docker/Dockerfile -t studyflow .

# ---------- Tang 1: build ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Chi chep file cau hinh va .csproj truoc de lop restore duoc cache khi chi doi code.
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/StudyFlow.Domain/StudyFlow.Domain.csproj src/StudyFlow.Domain/
COPY src/StudyFlow.Application/StudyFlow.Application.csproj src/StudyFlow.Application/
COPY src/StudyFlow.Infrastructure/StudyFlow.Infrastructure.csproj src/StudyFlow.Infrastructure/
COPY src/StudyFlow.Web/StudyFlow.Web.csproj src/StudyFlow.Web/
RUN dotnet restore src/StudyFlow.Web/StudyFlow.Web.csproj

COPY src/ src/
RUN dotnet publish src/StudyFlow.Web/StudyFlow.Web.csproj \
    --configuration Release --no-restore --output /app/publish /p:UseAppHost=false

# ---------- Tang 2: chay ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
ARG GIT_SHA=dev
WORKDIR /app
COPY --from=build /app/publish ./

# Khong chay bang root: image aspnet co san nguoi dung "app" (UID trong bien APP_UID).
USER $APP_UID

# ASP.NET Core trong container nghe cong 8080 (ASPNETCORE_HTTP_PORTS). Khong ghi file ra dia (host free dung dia tam).
ENV ASPNETCORE_ENVIRONMENT=Production
ENV APP_VERSION=$GIT_SHA
EXPOSE 8080

# Image aspnet khong co curl/wget nen thu /health bang socket cua bash.
HEALTHCHECK --interval=30s --timeout=5s --start-period=20s --retries=3 \
    CMD ["bash", "-c", "exec 3<>/dev/tcp/127.0.0.1/8080 && printf 'GET /health HTTP/1.0\r\nHost: localhost\r\n\r\n' >&3 && head -n 1 <&3 | grep -q ' 200 '"]

ENTRYPOINT ["dotnet", "StudyFlow.Web.dll"]
