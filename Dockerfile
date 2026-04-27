FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Transactioner/Transactioner.csproj Transactioner/
RUN dotnet restore Transactioner/Transactioner.csproj

COPY Transactioner/ Transactioner/
RUN dotnet publish Transactioner/Transactioner.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
ENV TRANSACTIONER_DATA_DIR=/app/data

COPY --from=build /app/publish .

RUN mkdir -p /app/data

EXPOSE 8080

ENTRYPOINT ["./Transactioner"]
