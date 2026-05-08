$(document).ready(function () {
    // Cập nhật số lượng khi bấm +/-
    $('.btn-plus').click(function () {
        var input = $(this).siblings('.qty-input');
        input.val(parseInt(input.val()) + 1).trigger('change');
    });

    $('.btn-minus').click(function () {
        var input = $(this).siblings('.qty-input');
        if (parseInt(input.val()) > 1) {
            input.val(parseInt(input.val()) - 1).trigger('change');
        }
    });

    // Cập nhật khi nhập tay
    $('.qty-input').change(function () {
        var qty = $(this).val();
        var cartId = $(this).data('id');

        $.post('/Cart/UpdateQuantity', { cartId: cartId, quantity: qty }, function (res) {
            if (res.success) {
                location.reload(); // Đơn giản nhất: reload để cập nhật lại tổng tiền
                // Nếu muốn mượt hơn (không reload), mình sẽ làm bản nâng cao sau
            } else {
                alert('Cập nhật thất bại!');
                location.reload();
            }
        });
    });

    // Xóa sản phẩm
    $('.btn-remove').click(function () {
        if (confirm('Xóa sản phẩm này khỏi giỏ hàng?')) {
            var cartId = $(this).data('id');
            $.post('/Cart/Remove', { cartId: cartId }, function () {
                location.reload();
            });
        }
    });
});
