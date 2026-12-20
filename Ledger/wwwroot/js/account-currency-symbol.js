// Le symbole affiché à côté du solde initial suit la devise choisie dans le formulaire du compte.
document.getElementById("Input_Currency")?.addEventListener("change", function () {
    const symbol = this.selectedOptions[0]?.dataset.symbol;
    const target = document.getElementById("initialBalanceCurrencySymbol");
    if (symbol && target) {
        target.textContent = symbol;
    }
});
