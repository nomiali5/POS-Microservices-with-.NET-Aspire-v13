FROM mcr.microsoft.com/dotnet/aspnet:10.0-preview AS base
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:10.0-preview AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["src/POS.ProductService/POS.ProductService.csproj", "src/POS.ProductService/"]
COPY ["src/POS.ServiceDefaults/POS.ServiceDefaults.csproj", "src/POS.ServiceDefaults/"]
COPY ["src/POS.Shared/POS.Shared.csproj", "src/POS.Shared/"]
RUN dotnet restore "src/POS.ProductService/POS.ProductService.csproj"
COPY . .
WORKDIR "/src/src/POS.ProductService"
RUN dotnet build "POS.ProductService.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "POS.ProductService.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "POS.ProductService.dll"]
