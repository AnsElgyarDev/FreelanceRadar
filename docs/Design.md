FreelanceRadar - Endpoints for the new tables
Based on spec sections 4.1, 4.2, 4.6, 4.7, 4.8, 5.1, 5.2, 22 and Claude's schema.

GENERAL RULES (apply to all)

- All routes under /api, all require auth except where marked PUBLIC.
- UserId always comes from the JWT claim, never from the body or route.
- Item by id: query WHERE Id = id AND UserId = currentUser. Not found = 404 (same for "not yours", so ids can't be probed).
- After any change to Education, Certification, Language, Track, CV, call the ProfileCompletion calculation again.
- Errors use your FieldErrors helper. Enums go out and come in as strings.

NAME MISMATCH vs spec (decide once)
Spec says: Education.GraduationDate, Certification.CertificateName, UserLanguage.Language / ProficiencyLevel, status NeedsReview.
Claude's schema says: EndDate, Name, LanguageName / Proficiency, status Completed.
Recommendation: keep the DB names as they are, and use the spec names in the DTOs (JSON) so the frontend matches the spec. Map in the endpoint.
Status: spec says "implement only the statuses the workflow needs". Completed = NeedsReview in practice. Keep Completed, tell the frontend it means "review now".

1. EDUCATION
   GET /api/profile/me/education
   POST /api/profile/me/education
   PUT /api/profile/me/education/{id}
   DELETE /api/profile/me/education/{id}
   EducationRequest: institution (required, max 200), degree (required, max 200), fieldOfStudy?, startDate?, graduationDate? (null = ongoing), description?
   Validation: graduationDate >= startDate (matches the check constraint).
   EducationResponse: id, institution, degree, fieldOfStudy, startDate, graduationDate, description
   Codes: 200 list, 201 create (Location header), 200 update, 204 delete, 400 validation, 404.

2. CERTIFICATIONS
   GET/POST /api/profile/me/certifications
   PUT/DELETE /api/profile/me/certifications/{id}
   CertificationRequest: certificateName (required), issuingOrganization?, issueDate?, expiryDate? (null = no expiry), credentialId?, credentialUrl? (must be absolute http/https)
   Validation: expiryDate >= issueDate.
   Response: same fields + id.

3. LANGUAGES
   GET/POST /api/profile/me/languages
   PUT/DELETE /api/profile/me/languages/{id}
   Request: language (required, max 100), proficiencyLevel (Basic | Conversational | Fluent | Native)
   Duplicate (same language, any case) = 409 Conflict. Catch it from the unique index too, not only a pre-check.
   Reject unknown enum strings with 400.

4. PROFESSIONAL TRACKS
   GET /api/tracks lookup list (seeded), id, name, slug
   GET /api/profile/me/tracks user's tracks: trackId, name, slug, level
   POST /api/profile/me/tracks body: trackId, level
   PUT /api/profile/me/tracks/{trackId} body: level
   DELETE /api/profile/me/tracks/{trackId}
   Why trackId in the route (not a row id): UserProfessionalTrack has a composite key (UserId, ProfessionalTrackId).
   POST of a track the user already has = 409. Unknown trackId = 400/404. Level per track, never global (spec 4.2).
   Optional later: PUT /api/profile/me/tracks to replace the whole set, like skills.

5. CV
   POST /api/profile/me/cv upload (multipart/form-data, field "file")
   GET /api/profile/me/cv metadata of current CV (null/404 if none)
   GET /api/profile/me/cv/download streams the file, owner only
   DELETE /api/profile/me/cv
   POST /api/profile/me/cv/analyze starts analysis -> 202 Accepted
   GET /api/profile/me/cv/analysis status + extracted data
   POST /api/profile/me/cv/analysis/confirm user-reviewed data -> saved to profile
   POST /api/profile/me/cv/analysis/discard
   Upload rules (spec 5.1): allow pdf, docx only, check extension AND content type AND magic bytes; max 5 MB; generate your own file name (Guid) - never use the uploaded name for the path; store outside wwwroot; never return StoragePath, only id + originalFileName + size + createdAt.
   Replace: upload when a CV exists = delete old file + row, create new (one CV per user).
   CV analysis statuses: Pending, Processing, Completed (NeedsReview), Failed, Confirmed.
   Flow: upload -> 201 {id,...}. analyze -> creates CvAnalysis Pending, returns 202 + status. Frontend polls GET analysis: Pending / Processing / Completed (review now) / Failed (errorMessage).
   For tomorrow's deadline: analyze can be a stub that sets Failed or returns empty ExtractedData. Real AI = P3. The endpoints and statuses still have to exist.
   Confirm body (ConfirmCvRequest): the data the user edited: professionalSummary?, tracks[{trackId, level}], skills[], experiences[], education[], certifications[]. Rules: allowed only when status = Completed (else 409); saves in one transaction; sets Status = Confirmed, ConfirmedAt; recalculates completion. Never save extracted data before this call (spec 5.2).
   Completion: a confirmed CV counts for the CV/Skills 30 points, skills alone also count (no need for both).

6. AUTH TOKENS (EmailVerificationToken, PasswordResetToken)
   POST /api/auth/verify-email PUBLIC body: token
   POST /api/auth/resend-verification PUBLIC body: email
   POST /api/auth/forgot-password PUBLIC body: email
   POST /api/auth/reset-password PUBLIC body: token, newPassword
   POST /api/auth/refresh PUBLIC body: refreshToken
   POST /api/auth/logout auth body: refreshToken (revoke it)
   Rules:

- Token = random 32 bytes (RandomNumberGenerator), sent as URL-safe base64 in the email link. Store only SHA-256 hash.
- Verify: find by hash, IsActive, set UsedAt, set User.IsEmailVerified = true.
- Resend / forgot: ALWAYS return 200 with the same message even if the email doesn't exist (no account enumeration). Invalidate older active tokens first. Add rate limit (e.g. 3 per hour per email/IP).
- Reset: valid token, validate password with the same rules as register, hash it, set UsedAt, revoke ALL refresh tokens of the user.
- Expiry: verification 24h, reset 1h.
- Email sending: put it behind an IEmailSender interface. For now a dev implementation that logs the link is fine.
- Refresh: rotation. Old refresh token revoked, new pair issued. Reuse of a revoked token = revoke the whole family.

7. PROFILE (existing endpoints, changes only)
   GET/PUT /api/profile/me: add city, timeZone, phoneNumber, additionalEmail, linkedInUrl, gitHubUrl, portfolioWebsiteUrl, availability?, preferredWorkType?.
   Validate: urls absolute http/https, phone max 30, timeZone must be a valid IANA id (TimeZoneInfo.FindSystemTimeZoneById works on Linux/.NET with ICU; on Windows convert or just check length).
   GET /api/profile/me/completion: percentage + missingFields[{key,label,weight}] (reuse ProfileCompletion).
   POST /api/users/me/photo (optional, same upload rules as CV, images only).

BUILD ORDER (for today)

1. Education, Certifications, Languages (same pattern, copy one for the other two) - fastest wins.
2. Tracks.
3. Auth: forgot / reset / verify / resend / refresh / logout.
4. CV upload / get / delete.
5. CV analyze (stub) / status / confirm / discard.
   After each group: test in Swagger, including "another user's id returns 404".
