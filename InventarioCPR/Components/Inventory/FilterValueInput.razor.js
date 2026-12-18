// Keeps the option chosen with the arrow keys visible inside the scrolling list.
export function reveal(id) {
    document.getElementById(id)?.scrollIntoView({ block: "nearest" });
}
