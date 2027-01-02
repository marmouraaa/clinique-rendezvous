# =========================
# Stage 1 : Build
# =========================
FROM eclipse-temurin:21-jdk AS build
WORKDIR /app

COPY pom.xml .
COPY mvnw .
COPY .mvn .mvn
COPY src src

RUN chmod +x mvnw && ./mvnw -B clean package -DskipTests

# =========================
# Stage 2 : Extract layers
# =========================
FROM eclipse-temurin:21-jdk AS layers
WORKDIR /app

COPY --from=build /app/target/*.jar app.jar
RUN java -Djarmode=tools -jar app.jar extract --layers --destination extracted

# =========================
# Stage 3 : Runtime
# =========================
FROM eclipse-temurin:21-jre
WORKDIR /app

COPY --from=layers /app/extracted/dependencies/ ./
COPY --from=layers /app/extracted/spring-boot-loader/ ./
COPY --from=layers /app/extracted/snapshot-dependencies/ ./
COPY --from=layers /app/extracted/application/ ./

EXPOSE 8081

ENTRYPOINT ["java", "-jar", "app.jar"]