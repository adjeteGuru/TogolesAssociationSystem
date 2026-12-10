# Stripe Webhook Testing Guide

## The Problem

Stripe webhooks require cryptographic signature verification to ensure the request actually came from Stripe. When testing locally with tools like Postman, you cannot generate valid Stripe signatures, which causes the error:

```
Stripe.StripeException: The signature header format is unexpected.
```

## Solutions

### Option 1: Use Stripe CLI (Recommended for Production-Ready Testing)

The Stripe CLI forwards real webhook events from Stripe's test environment to your local server with valid signatures.

1. **Install Stripe CLI**: https://stripe.com/docs/stripe-cli

2. **Login to your Stripe account**:
   ```bash
   stripe login
   ```

3. **Forward webhooks to your local endpoint**:
   ```bash
   stripe listen --forward-to https://localhost:7031/api/v1/memberships/stripe-webhook
   ```

4. **Trigger test events**:
   ```bash
   # Trigger a checkout session completed event
   stripe trigger checkout.session.completed
   
   # Trigger a payment intent succeeded event
   stripe trigger payment_intent.succeeded
   ```

### Option 2: Development Bypass Mode (For Quick Testing)

⚠️ **WARNING**: This bypasses security validation and should ONLY be used in development!

The application now supports a development-only bypass mode that's already enabled in `appsettings.Development.json`:

```json
"Stripe": {
  "BypassSignatureValidation": true
}
```

#### Testing with Postman in Bypass Mode

1. **Ensure you're running in Development environment**

2. **Create a POST request to**:
   ```
   POST https://localhost:7031/api/v1/memberships/stripe-webhook
   ```

3. **Headers** (you can put anything in Stripe-Signature when bypass is enabled):
   ```
   Content-Type: application/json
   Stripe-Signature: bypass
   ```

4. **Body** - Use a real Stripe event payload format:
   ```json
   {
     "id": "evt_test_webhook",
     "object": "event",
     "type": "checkout.session.completed",
     "data": {
       "object": {
         "id": "cs_test_123",
         "object": "checkout.session",
         "metadata": {
           "contributionId": "42ac9274-41e1-4574-aa3b-08de7d103c77"
         },
         "payment_status": "paid"
       }
     }
   }
   ```

5. **Check the logs** - You should see:
   ```
   ⚠️ DEVELOPMENT MODE: Bypassing Stripe signature validation. This should NEVER happen in production!
   ```

### Option 3: Use the Manual Payment Confirmation Endpoint

For admin/testing purposes, use the existing authorized endpoint:

```
POST https://localhost:7031/api/v1/memberships/confirm-payment
Authorization: Bearer <your-jwt-token>
Content-Type: application/json

{
  "id": "42ac9274-41e1-4574-aa3b-08de7d103c77"
}
```

## Valid Stripe Event Payload Examples

### Checkout Session Completed
```json
{
  "id": "evt_test_webhook",
  "object": "event",
  "type": "checkout.session.completed",
  "data": {
    "object": {
      "id": "cs_test_a1b2c3d4e5f6",
      "object": "checkout.session",
      "payment_status": "paid",
      "metadata": {
        "contributionId": "your-guid-here"
      }
    }
  }
}
```

### Payment Intent Succeeded
```json
{
  "id": "evt_test_webhook",
  "object": "event",
  "type": "payment_intent.succeeded",
  "data": {
    "object": {
      "id": "pi_test_a1b2c3d4e5f6",
      "object": "payment_intent",
      "status": "succeeded",
      "metadata": {
        "contributionId": "your-guid-here"
      }
    }
  }
}
```

## Security Notes

- The bypass mode **only works in Development environment**
- The bypass check validates both the config setting AND `IsDevelopment()`
- Production deployments will always enforce signature verification
- Never set `BypassSignatureValidation: true` in production config files

## Troubleshooting

### Error: "The signature header format is unexpected"
- You're trying to use real signature validation with an invalid signature
- Either use Stripe CLI or enable bypass mode for development

### Bypass mode not working
- Verify you're running in Development environment
- Check `appsettings.Development.json` has `"BypassSignatureValidation": true`
- Look for the warning log message about bypassing validation

### Event not processing
- Check your payload matches the exact Stripe event format (see examples above)
- Verify the `contributionId` in metadata exists in your database
- Check application logs for detailed error messages
