import type { components } from '@/api/generated/schema'

import { studentUser, tutorUser } from './auth'

type Conversation = components['schemas']['ConversationDto']
type Message = components['schemas']['MessageDto']
type Notification = components['schemas']['NotificationDto']

export const CONVERSATION_ID = '33333333-3333-4333-8333-333333333333'
export const TUTOR_PROFILE_ID = '44444444-4444-4444-8444-444444444444'

export function conversation(overrides: Partial<Conversation> = {}): Conversation {
  return {
    id: CONVERSATION_ID,
    counterpart: {
      id: tutorUser.id,
      fullName: tutorUser.fullName,
      role: 'Tutor',
      tutorProfileId: TUTOR_PROFILE_ID,
    },
    lastMessage: {
      id: 'm2',
      senderId: tutorUser.id,
      type: 'Text',
      preview: 'Cô gửi đề nhé',
      sentAt: '2026-11-11T12:02:00Z',
    },
    unreadCount: 1,
    lastMessageAt: '2026-11-11T12:02:00Z',
    createdAt: '2026-11-10T00:00:00Z',
    ...overrides,
  }
}

export function message(overrides: Partial<Message> = {}): Message {
  return {
    id: 'm1',
    conversationId: CONVERSATION_ID,
    senderId: studentUser.id,
    type: 'Text',
    content: 'Em chào cô',
    attachment: null,
    sentAt: '2026-11-11T12:00:00Z',
    clientMessageId: null,
    ...overrides,
  }
}

export function notification(overrides: Partial<Notification> = {}): Notification {
  return {
    id: 'n1',
    type: 'BookingConfirmed',
    title: 'Lịch học đã được xác nhận',
    body: 'Gia sư Lan đã xác nhận buổi T4 12/11.',
    data: { bookingId: '55555555-5555-4555-8555-555555555555' },
    createdAt: '2026-11-11T12:00:00Z',
    readAt: null,
    isRead: false,
    updatedAt: '2026-11-11T12:00:00Z',
    ...overrides,
  }
}

export function paged<T>(items: T[], page = 1, totalPages = 1) {
  return { items, page, pageSize: 20, totalCount: items.length, totalPages }
}
