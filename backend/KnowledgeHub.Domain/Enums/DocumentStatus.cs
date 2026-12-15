namespace KnowledgeHub.Domain.Enums;

public enum DocumentStatus
{
    Pending = 0,    // uploaded, waiting in the queue
    Processing = 1, // reading text + creating embeddings
    Ready = 2,      // can be used in chat
    Failed = 3,     // see Document.Error
}
