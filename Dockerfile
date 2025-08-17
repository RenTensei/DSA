FROM mcr.microsoft.com/dotnet/sdk:8.0

# Set working directory
WORKDIR /app

# Copy project files
COPY DSA.sln ./
COPY DSA/DSA.csproj ./DSA/
COPY DSA.Tests/DSA.Tests.csproj ./DSA.Tests/
COPY global.json ./

# Restore dependencies
RUN dotnet restore

# Copy source code
COPY DSA/ ./DSA/
COPY DSA.Tests/ ./DSA.Tests/

# Build the project
RUN dotnet build --no-restore

# Set environment variables for memory constraints
ENV DOTNET_GCHeapHardLimit=0x10000000  # 256MB heap limit
ENV DOTNET_GCAllowVeryLargeObjects=false  # Disable very large objects

# Expose port for monitoring (if needed)
EXPOSE 8080

# Default command - run tests
CMD ["dotnet", "test", "--filter", "Category=Chaos", "--verbosity", "normal"]
