# ---------- Etapa 1: compilar ----------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY api/SevenMPay.Api.csproj api/
RUN dotnet restore api/SevenMPay.Api.csproj
COPY api/ api/
RUN dotnet publish api/SevenMPay.Api.csproj -c Release -o /app --no-restore

# ---------- Etapa 2: imagem final (menor e sem o SDK) ----------
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
USER app
ENTRYPOINT ["dotnet", "SevenMPay.Api.dll"]
