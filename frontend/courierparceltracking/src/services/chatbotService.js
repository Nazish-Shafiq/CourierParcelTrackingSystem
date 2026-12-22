import axiosInstance from './api/axiosInstance'
import { API_PATHS } from './api/apiConfig'
import { ApiError, getResponseData } from './api/baseResponse'

export async function sendChatbotMessage(message, conversationId) {
  const response = await axiosInstance.post(
    API_PATHS.chatbot,
    { message, conversationId },
    { validateStatus: (status) => status < 500 || status === 502 },
  )

  if (response.status >= 400) {
    const body = response.data
    const data = body?.data
    const error = new ApiError(
      body?.message || 'The assistant could not process your message.',
      response.status,
    )
    if (Number.isInteger(data?.conversationId)) {
      error.conversationId = data.conversationId
    }
    throw error
  }

  const data = getResponseData(response.data)

  if (data?.success === false) {
    throw new ApiError('The assistant could not process your message.')
  }

  if (typeof data?.reply !== 'string' || !data.reply.trim()) {
    throw new ApiError('The assistant returned an invalid response.')
  }

  return {
    reply: data.reply.trim(),
    conversationId: data.conversationId,
  }
}

export async function getChatConversations() {
  const response = await axiosInstance.get(API_PATHS.chatbotConversations)
  const data = getResponseData(response.data)

  if (!Array.isArray(data)) {
    throw new ApiError('The server returned an invalid conversation list.')
  }

  return data
}

export async function getChatConversationMessages(conversationId) {
  const response = await axiosInstance.get(
    `${API_PATHS.chatbotConversations}/${conversationId}/messages`,
  )
  const data = getResponseData(response.data)

  if (!Array.isArray(data)) {
    throw new ApiError('The server returned invalid conversation messages.')
  }

  return data
}

export async function deleteChatConversation(conversationId) {
  await axiosInstance.delete(
    `${API_PATHS.chatbotConversations}/${conversationId}`,
  )
}
