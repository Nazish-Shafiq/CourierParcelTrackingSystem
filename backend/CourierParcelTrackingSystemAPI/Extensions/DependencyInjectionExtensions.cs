
using CourierParcelTrackingSystem.API.Entities;
using CourierParcelTrackingSystem.API.Repositories;
using CourierParcelTrackingSystem.API.Repositories.Implementations;
using CourierParcelTrackingSystem.API.Repositories.Interfaces;
using CourierParcelTrackingSystem.API.Services;
using CourierParcelTrackingSystem.API.Services.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace CourierParcelTrackingSystem.API.Extensions;

public static class DependencyInjectionExtensions
{
    public static IServiceCollection AddApplicationServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddHttpContextAccessor();

        // Repositories
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddScoped<IChatConversationRepository, ChatConversationRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<IHubRepository, HubRepository>();
        services.AddScoped<IParcelStatusRepository, ParcelStatusRepository>();
        services.AddScoped<IParcelRepository, ParcelRepository>();
        services.AddScoped<IAuthRepository, AuthRepository>();
        services.AddScoped<IRouteRepository, RouteRepository>();
        services.AddScoped<IParcelBookingRepository, ParcelBookingRepository>();
        services.AddScoped<IParcelTrackingRepository, ParcelTrackingRepository>();
        services.AddScoped<IDashboardRepository, DashboardRepository>();
        services.AddScoped<IReportsRepository, ReportsRepository>();
        services.AddScoped<ICourierRepository, CourierRepository>();
        services.AddScoped<IParcelAssignmentRepository, ParcelAssignmentRepository>();
        services.AddScoped<IScreenAssignmentRepository, ScreenAssignmentRepository>();
        services.AddScoped<IParcelDelayPredictionRepository, ParcelDelayPredictionRepository>();
        services.AddScoped<IKnowledgeDocumentRepository, KnowledgeDocumentRepository>();

        // Services
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<IHubService, HubService>();
        services.AddScoped<IParcelStatusService, ParcelStatusService>();
        services.AddScoped<IParcelService, ParcelService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IRouteService, RouteService>();
        services.AddScoped<IParcelBookingService, ParcelBookingService>();
        services.AddScoped<IParcelTrackingService, ParcelTrackingService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<ICustomerDashboardService, CustomerDashboardService>();
        services.AddScoped<IReportsService, ReportsService>();
        services.AddScoped<ICourierService, CourierService>();
        services.AddScoped<IParcelAssignmentService, ParcelAssignmentService>();
        services.AddScoped<IScreenAssignmentService, ScreenAssignmentService>();
        services.AddScoped<IParcelDelayPredictionService, ParcelDelayPredictionService>();
        services.AddScoped<IDocumentExtractionService, DocumentExtractionService>();
        services.AddScoped<ITextChunkingService, TextChunkingService>();
        services.AddScoped<IQdrantKnowledgeService, QdrantKnowledgeService>();
        services.AddScoped<IKnowledgeDocumentService, KnowledgeDocumentService>();
        services.AddScoped<IRagRetrievalService, RagRetrievalService>();

        // Password hashing
        services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

        // Audit log service
        services.AddScoped<IAuditLogService, AuditLogService>();

        // AI Chatbot repositories
        services.AddScoped<IAiPromptRepository, AiPromptRepository>();
        services.AddScoped<IAiRequestRepository, AiRequestRepository>();
        services.AddScoped<IAiModelRepository, AiModelRepository>();

        // AI Chatbot service
        services.AddScoped<IChatbotService, ChatbotService>();

        // HTTP Client
        services.AddHttpClient();

        // Qdrant vector database
        services.AddQdrant(configuration);

        // Gemini Embedding
        services.AddHttpClient<IGeminiEmbeddingService,GeminiEmbeddingService>();

        return services;
    }
}
