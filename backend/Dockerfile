FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY FotoAL.Api/FotoAL.Api.csproj FotoAL.Api/
RUN dotnet restore FotoAL.Api/FotoAL.Api.csproj
COPY FotoAL.Api/ FotoAL.Api/
RUN dotnet publish FotoAL.Api/FotoAL.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
RUN mkdir -p /app/private-storage
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "FotoAL.Api.dll"]
