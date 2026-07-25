# Build stage: SDK image compiles and publishes the app.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project files first so dependency restore is cached between builds.
COPY ModernDotNetBackend.sln .
COPY src/Roadmap.Domain/Roadmap.Domain.csproj src/Roadmap.Domain/
COPY src/Roadmap.Application/Roadmap.Application.csproj src/Roadmap.Application/
COPY src/Roadmap.Infrastructure/Roadmap.Infrastructure.csproj src/Roadmap.Infrastructure/
COPY src/Roadmap.Api/Roadmap.Api.csproj src/Roadmap.Api/
RUN dotnet restore src/Roadmap.Api/Roadmap.Api.csproj

COPY src/ src/
RUN dotnet publish src/Roadmap.Api/Roadmap.Api.csproj -c Release -o /app/publish --no-restore

# Runtime stage: small ASP.NET image, non-root user.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

# The app runs as a non-root user, so give it a writable data directory
# for the SQLite file (mount a volume here in real deployments).
RUN mkdir /data && chown $APP_UID /data
ENV ConnectionStrings__Default="Data Source=/data/roadmap.db"
USER $APP_UID
ENTRYPOINT ["dotnet", "Roadmap.Api.dll"]
