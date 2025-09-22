# --- Stage 1: Build and publish the solution ---
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy everything and restore
COPY . .
RUN dotnet restore blazor.sln

# Publish the entire solution (API + Client)
RUN dotnet publish blazor.sln -c Release -o /app/publish

# --- Stage 2: Create the runtime image ---
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Set Kestrel to listen on all network interfaces on port 80
ENV ASPNETCORE_URLS=http://+:80

# Copy published files from build stage
COPY --from=build /app/publish .

# The entry point runs the server project (which also serves the client)
ENTRYPOINT ["dotnet", "EbaySearch.Api.dll"]
    