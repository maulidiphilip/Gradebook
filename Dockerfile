# Stage 1: build the app
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY SchoolResults.csproj .
RUN dotnet restore
COPY . .
RUN dotnet publish SchoolResults.csproj -c Release -o /app

# Stage 2: a smaller image that only runs it
FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app .
RUN mkdir /keys && chown $APP_UID /keys
USER $APP_UID
ENTRYPOINT ["dotnet", "SchoolResults.dll"]
