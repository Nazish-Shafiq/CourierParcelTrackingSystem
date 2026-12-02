import axiosInstance from './api/axiosInstance'
import { API_PATHS } from './api/apiConfig'
import { ApiError, getResponseData } from './api/baseResponse'

export async function sendChatbotMessage(message) {
  const response = await axiosInstance.post(API_PATHS.chatbot, { message })
  const data = getResponseData(response.data)

  if (data?.success === false) {
    throw new ApiError('The assistant could not process your message.')
  }

  if (typeof data?.reply !== 'string' || !data.reply.trim()) {
    throw new ApiError('The assistant returned an invalid response.')
  }

  return data.reply.trim()
}
