import { NotePencilIcon } from '@phosphor-icons/react'
import { useState } from 'react'
import { Link } from 'react-router'

import { Button } from '@/components/ui/button'
import type { Booking } from '@/features/booking/queries'
import { strings } from '@/lib/i18n/vi'

import { STUDENT_ASSIGNMENTS_PATH, TUTOR_ASSIGNMENTS_PATH } from '../paths'
import { bookingAcceptsAssignments } from '../rules'
import { CreateAssignmentDialog } from './CreateAssignmentDialog'

const t = strings.assignments.bookingCard

/**
 * Thẻ "Bài tập" ở cột phải chi tiết lịch học. Gia sư: nút "Giao bài tập" (mở Dialog) khi lịch còn
 * nhận bài; học viên: liên kết tới danh sách bài tập.
 */
export function AssignmentBookingCard({
  booking,
  isTutor,
}: {
  booking: Booking
  isTutor: boolean
}) {
  const [open, setOpen] = useState(false)
  const accepts = bookingAcceptsAssignments(booking.status)
  return (
    <section
      aria-labelledby="booking-assignments-title"
      className="rounded-card border border-border bg-surface p-5"
    >
      <h2
        id="booking-assignments-title"
        className="mb-2 font-sans text-base font-semibold tracking-normal text-foreground"
      >
        {t.title}
      </h2>
      <p className="text-sm text-muted-foreground">
        {isTutor ? (accepts ? t.tutorHint : t.tutorInactive) : t.studentHint}
      </p>
      <div className="mt-4 flex flex-wrap gap-2">
        {isTutor && accepts && (
          <Button onClick={() => setOpen(true)}>
            <NotePencilIcon aria-hidden="true" />
            {strings.assignments.create.open}
          </Button>
        )}
        <Button asChild variant={isTutor && accepts ? 'ghost' : 'secondary'}>
          <Link to={isTutor ? TUTOR_ASSIGNMENTS_PATH : STUDENT_ASSIGNMENTS_PATH}>
            {isTutor ? t.viewAllTutor : t.viewAll}
          </Link>
        </Button>
      </div>
      {isTutor && accepts && (
        <CreateAssignmentDialog
          bookingId={booking.id}
          studentName={booking.studentName}
          subjectName={booking.subjectName}
          open={open}
          onOpenChange={setOpen}
        />
      )}
    </section>
  )
}
