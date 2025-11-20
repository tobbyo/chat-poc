# Chat RAG Chatbot

This project is a proof-of-concept chatbot that answers questions using **internal AMI documentation** (DOCX/PDF).  
It uses **Azure AI Search** for indexing and retrieval, and **Azure OpenAI** for embeddings and chat completions.

---

## ⚙️ Architecture

1. **Blob Storage** – holds source DOCX/PDF files.
2. **Azure AI Search** – cracks documents, chunks content, runs OCR, and stores:
   - `chunk` (text snippet)
   - `title` (filename)
   - `chunk_id`, `parent_id`
   - `text_vector` (1536-dim embedding)
3. **Azure OpenAI**
   - `text-embedding-3-small` → for embeddings (vectorization).
   - `gpt-4o-mini` (or similar) → for final chat completions.
4. **ASP.NET Core API**
   - `EmbeddingService` → gets one embedding for each user query.
   - `SearchService` → hybrid query (keyword + vector) against Azure AI Search.
   - `ChatbotController` → builds context from top hits and asks Azure OpenAI for the answer.

---

## 🛠️ Azure Setup

### 1. Resource Group
Create a new RG in your **Visual Studio subscription** to keep things isolated.

### 2. Blob Storage
- Create a Storage Account (Standard, LRS).
- Add a container `docs`.
- Upload DOCX/PDF files you want indexed.

### 3. Azure AI Search
- Create a Search Service (Free tier works for POC).
- Use the **Import Data Wizard**:
  - Source: your Blob container.
  - Choose **RAG** scenario.
  - Enable **OCR** if your docs have images with text.
  - Select your embedding model deployment.
  - Create index `docs-index` with fields:
    - `chunk_id` (key)
    - `parent_id`
    - `chunk` (searchable, retrievable)
    - `title` (retrievable)
    - `text_vector` (Collection(Edm.Single), 1536 dims, vector search enabled)

### 4. Azure OpenAI
- Create an Azure OpenAI resource in the same region.
- Deploy:
  - **Embedding model**: `text-embedding-3-small` → deployment name `embedding-sm`.
  - **Chat model**: `gpt-4o-mini` (or `gpt-35-turbo`) → deployment name `chat-gpt4o`.

### 5. Keys & Endpoints
- **Search**: copy Endpoint + Admin Key.
- **OpenAI**: copy Endpoint + Resource Key (works for both embeddings + chat).

---

## 🔧 Configuration

Update `appsettings.json`:

```json
{
  "Search": {
    "Endpoint": "https://<search-service>.search.windows.net",
    "IndexName": "docs-index",
    "ApiKey": "<SEARCH-ADMIN-KEY>"
  },
  "OpenAI": {
    "Endpoint": "https://<openai-resource>.openai.azure.com/",
    "ApiKey": "<AOAI-RESOURCE-KEY>",
    "EmbeddingDeployment": "embedding-sm",
    "ChatDeployment": "chat-gpt4o"
  }
}
```
## 🚀 Running

1. **Run the API:**

    ```bash
    dotnet run --project Chat.Api
    ```

2. **Send a query:**

    ```http
    POST http://localhost:5000/api/chatbot
    Content-Type: application/json

    {
        "question": "How does AMI send purchase requisitions to SAP?"
    }
    ```

3. **The controller:**
   - Embeds the query with Azure OpenAI.
   - Runs a hybrid search against `docs-index`.
   - Builds context from top chunks.
   - Calls Azure OpenAI Chat to generate the answer.

## 📜 Commit History

- feat(chatbot): switch retrieval to Azure AI Search with hybrid keyword+vector queries
  - Added `EmbeddingService` (Azure OpenAI).
  - Added `SearchService` (Azure AI Search).
  - Updated `ChatbotController` to use top search hits instead of in-memory chunks.

## ✅ Next Improvements

- Add response **streaming** for chat answers.
- Log token usage and costs (`response.Value.Usage` in SDK).
- Add reranking (Cohere / BGE cross-encoder).
- Add UI front-end to visualize answers + source citations.