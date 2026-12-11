FROM maven:3.9-eclipse-temurin-17 AS build
WORKDIR /src
COPY . .
RUN mvn -B package -DskipTests
FROM eclipse-temurin:17-jre
WORKDIR /app
COPY --from=build /src/target/bff-1.0.0.jar app.jar
USER 10001
ENTRYPOINT ["java","-jar","app.jar"]
