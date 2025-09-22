//window.startStripePayment = async function(clientSecret) {
//    const stripe = Stripe("pk_test_51S9Q8oCGeOOV4XzI5kRdhAvwA9lLKAoEe5qSe9Eo9L0PIMnyBJWnqbZwbaK7QbNnVwEaQ6HdHUHc6L3ln6kg4Ms800DJ0XX435");
//    const { error, paymentIntent } = await stripe.confirmCardPayment(clientSecret, {
//        payment_method: {
//            card: {
//                // Create and mount a card element if desired, or use a test card
//                number: '4242424242424242',
//                exp_month: 12,
//                exp_year: 2025,
//                cvc: '123'
//            }
//        }
//    });

//    if (error) {
//        console.error(error.message);
//        alert("Payment failed: " + error.message);
//    } else if (paymentIntent.status === 'succeeded') {
//        alert("Payment successful!");
//    }
//}

window.redirectTo = function (url) {
    window.location.assign(url);
}