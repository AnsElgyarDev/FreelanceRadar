FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080

# TLS is terminated by the reverse proxy; honour X-Forwarded-Proto/For
ENV ASPNETCORE_FORWARDEDHEADERS_ENABLED=true

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first, so this layer is cached until the .csproj changes
COPY ["src/FreelanceRadar/FreelanceRadar.csproj", "src/FreelanceRadar/"]
RUN dotnet restore "src/FreelanceRadar/FreelanceRadar.csproj"

COPY . .
RUN dotnet publish "src/FreelanceRadar/FreelanceRadar.csproj" \
    -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .

# Do not run as root (the user "app" ships with the aspnet image)
USER $APP_UID

ENTRYPOINT ["dotnet", "FreelanceRadar.dll"]