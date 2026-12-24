# 0002: Delete a customer's name and phone by clearing them, and keep the booking history

- **Status:** Accepted (implemented 2026-12-24)
- **Date:** 2026-12-24

## Context

The API does not store customer details yet. When it does, the salon needs the name and phone number to contact the customer.

Under UK GDPR, a customer can ask for their personal data to be erased, so the system must be able to remove it. The salon also needs its booking history, for example to count how busy the chair is. Deleting whole rows would remove that history.

Backups keep copies after a delete, and restoring a backup can bring deleted data back.

## Decision

1. **Keep customer details in one `Customer` row,** not on each booking. A booking refers to its customer by `CustomerId`. Deletion then changes one row.
2. **Deletion clears the name and phone, and sets `DeletedAt`.** The row and its `Id` stay, and bookings keep their `CustomerId`. Once the name and phone are gone, the `CustomerId` does not identify anyone.
3. **Refuse deletion while the customer has upcoming active bookings** (409). The salon needs the phone number to reach them. Once those bookings have passed, deletion is allowed.
4. **Deletion is idempotent.** A second call changes nothing and returns 204.
5. **Keep a deletion register:** the list of deleted `CustomerId`s, with no personal data in it. After a backup restore, the register is used to clear the same customers again.
6. **Never log a name or phone number.** Logs and error messages use the `CustomerId` only.
7. **Cancel queued messages** for the customer at deletion, once reminders exist, so no message goes out with the old details.
8. **Tests and seed data use made-up names and phone numbers only.**

## Flow

```
Staff: DELETE /customers/{id}/personal-data
  1. Customer not found → 404. Already deleted → 204, nothing changes.
  2. Upcoming active bookings exist → 409, listing their times.
  3. One transaction: clear Name and Phone, set DeletedAt, cancel queued messages,
     and add the CustomerId to the deletion register.
  4. Log "personal data deleted for CustomerId X". No name, no phone.
  5. Return 204.
```

## Consequences

- The booking history stays for business records, without personal details.
- Backups keep personal data until they expire. The hosting provider's backup retention must be written down before go-live.
- The deletion register is the only place that refers to deleted customers, and it holds no personal data.
- Staff endpoints are protected by one shared key, sent in the `X-Staff-Key` header. That is enough for one salon, but it is not user accounts. Review it before go-live.
- Financial records, such as invoices, may have to be kept for a set number of years. That can conflict with erasure, so the salon must confirm the rule with its adviser. This is a design decision, not legal advice.

## Not decided

- Whether customers can request deletion themselves. That needs identity checks first.
- How long the deletion register is kept.
