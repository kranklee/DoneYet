// The only script on the site: replay the stamp "thunk" on the item that just changed,
// so after a status change (PATCH + redirect) the eye lands on the right line.
(function () {
  var id = document.body.getAttribute("data-stamped");
  if (!id) return;
  var row = document.getElementById(id);
  if (!row) return;
  var stamp = row.querySelector(".stamp");
  if (stamp) stamp.classList.add("just-stamped");
  if (row.getBoundingClientRect().top > window.innerHeight) row.scrollIntoView({ block: "center" });
})();
